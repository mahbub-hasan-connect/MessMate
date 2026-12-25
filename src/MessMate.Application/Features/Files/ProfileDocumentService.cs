using MessMate.Application.Common;
using MessMate.Application.Common.Exceptions;
using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Files;

/// <summary>
/// Optional identity documents (NID, birth certificate, job ID card, student ID card) of a user.
/// </summary>
/// <remarks>
/// Who sees what:
/// <list type="bullet">
/// <item>Each user uploads, replaces and deletes their own documents (no approval needed).</item>
/// <item>Documents are seen only by the owner and by the Manager of a mess the owner is active in;
/// co-hosts and other members never see them (FR-PRIV-02).</item>
/// </list>
/// Files are checked by their first bytes (<see cref="FileRules"/>) and kept in <see cref="IFileStore"/>.
/// </remarks>
public sealed class ProfileDocumentService(
    IMemberProfileRepository profiles,
    IMemberDocumentRepository documents,
    IMessRepository messes,
    IFileStore fileStore,
    TimeProvider clock)
{
    /// <summary>The signed-in user's uploaded documents.</summary>
    public async Task<IReadOnlyList<DocumentResponse>> ListMyDocumentsAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        (await documents.ListAsync(userId, cancellationToken)).Select(DocumentResponse.From).ToList();

    /// <summary>Uploads or replaces one of the signed-in user's documents.</summary>
    /// <exception cref="DomainException">When the kind is unknown, or the file is not allowed or too big.</exception>
    public async Task<DocumentResponse> UploadDocumentAsync(
        Guid userId,
        DocumentKind kind,
        FileUpload upload,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new DomainException(MemberDocument.UnknownKindMessage);
        }

        await RequireProfileAsync(userId, cancellationToken);
        var (bytes, type) = await ReadAsync(upload, cancellationToken);
        var key = await fileStore.SaveAsync(bytes, type.Extension, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;

        var document = await documents.FindAsync(userId, kind, cancellationToken);
        var oldKey = document?.StorageKey;
        if (document is null)
        {
            document = MemberDocument.Create(userId, kind, upload.FileName, type.ContentType, bytes.Length, key, now);
            documents.Add(document);
        }
        else
        {
            document.Replace(upload.FileName, type.ContentType, bytes.Length, key, now);
        }

        try
        {
            await documents.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Nothing points at the new file, so an identity document must not stay behind.
            await fileStore.DeleteAsync(key, CancellationToken.None);
            throw;
        }

        if (oldKey is not null)
        {
            await fileStore.DeleteAsync(oldKey, cancellationToken);
        }

        return DocumentResponse.From(document);
    }

    /// <summary>Deletes one of the signed-in user's documents, if uploaded.</summary>
    public async Task DeleteDocumentAsync(Guid userId, DocumentKind kind, CancellationToken cancellationToken = default)
    {
        var document = await documents.FindAsync(userId, kind, cancellationToken);
        if (document is null)
        {
            return;
        }

        documents.Remove(document);
        await documents.SaveChangesAsync(cancellationToken);
        await fileStore.DeleteAsync(document.StorageKey, cancellationToken);
    }

    /// <summary>Opens one of the signed-in user's documents.</summary>
    /// <exception cref="NotFoundException">When it is not uploaded.</exception>
    public Task<FileDownload> GetMyDocumentAsync(Guid userId, DocumentKind kind, CancellationToken cancellationToken = default) =>
        DocumentOfAsync(userId, kind, cancellationToken);

    /// <summary>A member's documents, for the mess Manager only.</summary>
    /// <exception cref="ForbiddenAccessException">When the caller is not the Manager.</exception>
    public async Task<IReadOnlyList<DocumentResponse>> ListMemberDocumentsAsync(
        Guid callerId,
        Guid messId,
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        var member = await ManagerViewOfAsync(callerId, messId, memberId, cancellationToken);
        return await ListMyDocumentsAsync(member.UserId, cancellationToken);
    }

    /// <summary>Opens a member's document, for the mess Manager only.</summary>
    /// <exception cref="ForbiddenAccessException">When the caller is not the Manager.</exception>
    /// <exception cref="NotFoundException">When the member or document does not exist.</exception>
    public async Task<FileDownload> GetMemberDocumentAsync(
        Guid callerId,
        Guid messId,
        Guid memberId,
        DocumentKind kind,
        CancellationToken cancellationToken = default)
    {
        var member = await ManagerViewOfAsync(callerId, messId, memberId, cancellationToken);
        return await DocumentOfAsync(member.UserId, kind, cancellationToken);
    }

    // ---------------------------------------------------------------- Helpers

    private async Task<MemberProfile> RequireProfileAsync(Guid userId, CancellationToken cancellationToken) =>
        await profiles.FindByUserIdAsync(userId, cancellationToken)
        ?? throw new DomainException("Fill in your personal details first.");

    private async Task<MessMember> ManagerViewOfAsync(Guid callerId, Guid messId, Guid memberId, CancellationToken cancellationToken)
    {
        var mess = await messes.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, callerId);
        return ActiveMember(mess, memberId);
    }

    private static MessMember ActiveMember(Mess mess, Guid memberId) =>
        mess.Members.SingleOrDefault(m => m.Id == memberId && m.IsActive)
        ?? throw new NotFoundException("Member not found.");

    private async Task<FileDownload> DocumentOfAsync(Guid userId, DocumentKind kind, CancellationToken cancellationToken)
    {
        var document = await documents.FindAsync(userId, kind, cancellationToken)
            ?? throw new NotFoundException("Document not uploaded.");
        var content = await fileStore.OpenAsync(document.StorageKey, cancellationToken)
            ?? throw new NotFoundException("Document file is missing. Please upload it again.");
        return new FileDownload(content, document.ContentType, document.FileName);
    }

    /// <summary>Reads the upload into memory (at most 5 MB) and checks its type.</summary>
    private static async Task<(MemoryStream Bytes, FileRules.FileType Type)> ReadAsync(
        FileUpload upload,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(upload);
        if (upload.Length > FileRules.MaxBytes)
        {
            throw new DomainException("The file is too big. The limit is 5 MB.");
        }

        var bytes = new MemoryStream();
        await upload.Content.CopyToAsync(bytes, cancellationToken);
        var header = bytes.GetBuffer().AsSpan(0, (int)Math.Min(bytes.Length, FileRules.HeaderLength));
        var type = FileRules.CheckDocument(header, bytes.Length);
        bytes.Position = 0;
        return (bytes, type);
    }
}
