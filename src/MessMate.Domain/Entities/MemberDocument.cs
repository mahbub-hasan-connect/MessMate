using MessMate.Domain.Common;
using MessMate.Domain.Enums;

namespace MessMate.Domain.Entities;

/// <summary>
/// One uploaded identity document (NID, birth certificate, job or student ID card) of a user. A user keeps at most one
/// file per kind; a new upload replaces the old one.
/// </summary>
/// <remarks>
/// Privacy: only the owner and the Manager of a mess the owner belongs to may see it (FR-PRIV-02). That is
/// checked in the Application layer. The file itself lives in file storage under <see cref="StorageKey"/>.
/// </remarks>
public sealed class MemberDocument : BaseEntity
{
    /// <summary>Maximum length of the original file name kept for display.</summary>
    public const int FileNameMaxLength = 200;

    /// <summary>Maximum length of a storage key.</summary>
    public const int StorageKeyMaxLength = 260;

    /// <summary>Maximum length of a content type such as <c>application/pdf</c>.</summary>
    public const int ContentTypeMaxLength = 100;

    /// <summary>Shown when the kind is not one of <see cref="DocumentKind"/>.</summary>
    public const string UnknownKindMessage = "Choose NID, birth certificate, job ID card or student ID card.";

    // Required by EF Core to rebuild the object from the database.
    private MemberDocument()
    {
    }

    /// <summary>The user (account) the document belongs to.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Which document this is.</summary>
    public DocumentKind Kind { get; private set; }

    /// <summary>The file name the user uploaded, for display and download.</summary>
    public string FileName { get; private set; } = string.Empty;

    /// <summary>The checked content type (from the file's own bytes, not the browser's claim).</summary>
    public string ContentType { get; private set; } = string.Empty;

    /// <summary>File size in bytes.</summary>
    public long SizeBytes { get; private set; }

    /// <summary>Where the file is kept in file storage.</summary>
    public string StorageKey { get; private set; } = string.Empty;

    /// <summary>When the current file was uploaded (UTC).</summary>
    public DateTime UploadedAtUtc { get; private set; }

    /// <summary>Records a newly uploaded document.</summary>
    /// <exception cref="DomainException">When a value is missing or too long.</exception>
    public static MemberDocument Create(
        Guid userId,
        DocumentKind kind,
        string fileName,
        string contentType,
        long sizeBytes,
        string storageKey,
        DateTime uploadedAtUtc)
    {
        var document = new MemberDocument { UserId = userId, Kind = kind };
        document.Replace(fileName, contentType, sizeBytes, storageKey, uploadedAtUtc);
        return document;
    }

    /// <summary>Points the document at a newly uploaded file (the caller deletes the old file).</summary>
    /// <exception cref="DomainException">When a value is missing or too long.</exception>
    public void Replace(string fileName, string contentType, long sizeBytes, string storageKey, DateTime uploadedAtUtc)
    {
        if (!Enum.IsDefined(Kind))
        {
            throw new DomainException(UnknownKindMessage);
        }

        if (sizeBytes <= 0)
        {
            throw new DomainException("The file is empty.");
        }

        FileName = CleanFileName(fileName);
        ContentType = Guard.Required(contentType, "Content type", ContentTypeMaxLength);
        StorageKey = Guard.Required(storageKey, "Storage key", StorageKeyMaxLength);
        SizeBytes = sizeBytes;
        UploadedAtUtc = uploadedAtUtc;
    }

    /// <summary>Keeps only the name part of what the browser sent, shortened to fit.</summary>
    private static string CleanFileName(string? fileName)
    {
        var name = Path.GetFileName((fileName ?? string.Empty).Replace('\\', '/')).Trim();
        if (name.Length == 0)
        {
            name = "document";
        }

        return name.Length <= FileNameMaxLength ? name : name[^FileNameMaxLength..];
    }
}
