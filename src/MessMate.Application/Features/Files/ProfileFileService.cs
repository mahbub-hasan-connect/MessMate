using MessMate.Application.Common;
using MessMate.Application.Common.Exceptions;
using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Files;

/// <summary>
/// Profile photo and identity documents (NID, birth certificate, passport) of a user.
/// </summary>
/// <remarks>
/// Who sees what:
/// <list type="bullet">
/// <item>Each user uploads, replaces and deletes their own photo and documents (no approval needed).</item>
/// <item>A photo is seen by the owner and by active members of a mess the owner is active in.</item>
/// <item>Documents are seen only by the owner and by the Manager of a mess the owner is active in;
/// co-hosts and other members never see them (FR-PRIV-02).</item>
/// </list>
/// Files are checked by their first bytes (<see cref="FileRules"/>) and kept in <see cref="IFileStore"/>.
/// </remarks>
public sealed class ProfileFileService(
    IMemberProfileRepository profiles,
    IMemberDocumentRepository documents,
    IMessRepository messes,
    IFileStore fileStore,
    TimeProvider clock)
{
    private const string PhotoName = "photo";

    // ---------------------------------------------------------------- Photo

    /// <summary>Sets or replaces the signed-in user's profile photo.</summary>
    /// <exception cref="DomainException">When the file is not an allowed picture or is too big.</exception>
    public async Task SetPhotoAsync(Guid userId, FileUpload upload, CancellationToken cancellationToken = default)
    {
        var profile = await RequireProfileAsync(userId, cancellationToken);
        var (bytes, type) = await ReadAsync(upload, FileRules.CheckPhoto, cancellationToken);

        var key = await fileStore.SaveAsync(bytes, type.Extension, cancellationToken);
        var old = profile.PhotoPath;
        profile.SetPhoto(key);
        await profiles.SaveChangesAsync(cancellationToken);

        if (old is not null)
        {
            await fileStore.DeleteAsync(old, cancellationToken);
        }
    }

    /// <summary>Removes the signed-in user's profile photo, if any.</summary>
    public async Task RemovePhotoAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var profile = await RequireProfileAsync(userId, cancellationToken);
        if (profile.PhotoPath is not { } old)
        {
            return;
        }

        profile.SetPhoto(null);
        await profiles.SaveChangesAsync(cancellationToken);
        await fileStore.DeleteAsync(old, cancellationToken);
    }

    /// <summary>The signed-in user's own photo.</summary>
    /// <exception cref="NotFoundException">When there is no photo.</exception>
    public async Task<FileDownload> GetMyPhotoAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await PhotoOfAsync(userId, cancellationToken);

    /// <summary>A mess member's photo, for anyone active in the same mess.</summary>
    /// <exception cref="ForbiddenAccessException">When the caller is not an active member of the mess.</exception>
    /// <exception cref="NotFoundException">When the member or the photo does not exist.</exception>
    public async Task<FileDownload> GetMemberPhotoAsync(
        Guid callerId,
        Guid messId,
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        var mess = await messes.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireActiveMember(mess, callerId);
        return await PhotoOfAsync(ActiveMember(mess, memberId).UserId, cancellationToken);
    }

    // ---------------------------------------------------------------- Documents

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
            throw new DomainException("Choose NID, birth certificate or passport.");
        }

        await RequireProfileAsync(userId, cancellationToken);
        var (bytes, type) = await ReadAsync(upload, FileRules.CheckDocument, cancellationToken);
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

        await documents.SaveChangesAsync(cancellationToken);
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

    private async Task<FileDownload> PhotoOfAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await profiles.FindByUserIdAsync(userId, cancellationToken);
        if (profile?.PhotoPath is not { } key)
        {
            throw new NotFoundException("No profile photo.");
        }

        var content = await fileStore.OpenAsync(key, cancellationToken) ?? throw new NotFoundException("No profile photo.");
        return new FileDownload(content, ContentTypeOf(key), PhotoName + Path.GetExtension(key));
    }

    private async Task<FileDownload> DocumentOfAsync(Guid userId, DocumentKind kind, CancellationToken cancellationToken)
    {
        var document = await documents.FindAsync(userId, kind, cancellationToken)
            ?? throw new NotFoundException("Document not uploaded.");
        var content = await fileStore.OpenAsync(document.StorageKey, cancellationToken)
            ?? throw new NotFoundException("Document file is missing. Please upload it again.");
        return new FileDownload(content, document.ContentType, document.FileName);
    }

    private static string ContentTypeOf(string key) => Path.GetExtension(key).ToUpperInvariant() switch
    {
        ".PNG" => "image/png",
        ".WEBP" => "image/webp",
        _ => "image/jpeg",
    };

    /// <summary>Reads the upload into memory (at most 5 MB) and checks its type.</summary>
    private static async Task<(MemoryStream Bytes, FileRules.FileType Type)> ReadAsync(
        FileUpload upload,
        Func<ReadOnlySpan<byte>, long, FileRules.FileType> check,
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
        var type = check(header, bytes.Length);
        bytes.Position = 0;
        return (bytes, type);
    }
}
