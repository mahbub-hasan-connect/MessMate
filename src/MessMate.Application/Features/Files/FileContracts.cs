using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Files;

/// <summary>A file as it arrives from an upload form.</summary>
/// <param name="FileName">The name the browser sent.</param>
/// <param name="Length">Size in bytes.</param>
/// <param name="Content">The file bytes.</param>
public sealed record FileUpload(string FileName, long Length, Stream Content);

/// <summary>A stored file ready to send back to the browser.</summary>
/// <param name="Content">The file bytes; the caller disposes the stream.</param>
/// <param name="ContentType">Its content type.</param>
/// <param name="FileName">Name to download it as.</param>
public sealed record FileDownload(Stream Content, string ContentType, string FileName);

/// <summary>One uploaded identity document, without its bytes.</summary>
public sealed record DocumentResponse(
    DocumentKind Kind,
    string FileName,
    string ContentType,
    long SizeBytes,
    DateTime UploadedAtUtc)
{
    internal static DocumentResponse From(MemberDocument document) => new(
        document.Kind, document.FileName, document.ContentType, document.SizeBytes, document.UploadedAtUtc);
}
