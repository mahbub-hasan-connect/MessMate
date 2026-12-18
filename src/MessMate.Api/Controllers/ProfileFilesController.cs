using MessMate.Api.Extensions;
using MessMate.Application.Features.Files;
using MessMate.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>
/// Profile photo and identity documents (NID, birth certificate, passport). Uploads are multipart forms with
/// one <c>file</c> field: JPG, PNG or WebP for a photo; JPG, PNG or PDF for a document; at most 5 MB.
/// </summary>
/// <param name="files">The use-case service this controller delegates to.</param>
[ApiController]
[Authorize]
public sealed class ProfileFilesController(ProfileFileService files) : ControllerBase
{
    // A little over 5 MB, for the form around the file.
    private const long UploadLimit = FileRules.MaxBytes + (64 * 1024);

    /// <summary>Sets or replaces the signed-in user's photo.</summary>
    [HttpPut("api/profile/photo")]
    [RequestSizeLimit(UploadLimit)]
    public async Task<IActionResult> SetPhoto(IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        await files.SetPhotoAsync(User.GetUserId(), new FileUpload(file.FileName, file.Length, content), cancellationToken);
        return NoContent();
    }

    /// <summary>Removes the signed-in user's photo.</summary>
    [HttpDelete("api/profile/photo")]
    public async Task<IActionResult> RemovePhoto(CancellationToken cancellationToken)
    {
        await files.RemovePhotoAsync(User.GetUserId(), cancellationToken);
        return NoContent();
    }

    /// <summary>The signed-in user's photo (404 when there is none).</summary>
    [HttpGet("api/profile/photo")]
    public async Task<IActionResult> GetPhoto(CancellationToken cancellationToken) =>
        Send(await files.GetMyPhotoAsync(User.GetUserId(), cancellationToken), inline: true);

    /// <summary>A member's photo, for anyone active in the same mess.</summary>
    [HttpGet("api/messes/{messId:guid}/members/{memberId:guid}/photo")]
    public async Task<IActionResult> GetMemberPhoto(Guid messId, Guid memberId, CancellationToken cancellationToken) =>
        Send(await files.GetMemberPhotoAsync(User.GetUserId(), messId, memberId, cancellationToken), inline: true);

    /// <summary>The signed-in user's uploaded documents.</summary>
    [HttpGet("api/profile/documents")]
    public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> ListDocuments(CancellationToken cancellationToken) =>
        Ok(await files.ListMyDocumentsAsync(User.GetUserId(), cancellationToken));

    /// <summary>Uploads or replaces one document (kind: Nid, BirthCertificate or Passport).</summary>
    [HttpPut("api/profile/documents/{kind}")]
    [RequestSizeLimit(UploadLimit)]
    public async Task<ActionResult<DocumentResponse>> UploadDocument(DocumentKind kind, IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return Ok(await files.UploadDocumentAsync(
            User.GetUserId(), kind, new FileUpload(file.FileName, file.Length, content), cancellationToken));
    }

    /// <summary>Deletes one of the signed-in user's documents.</summary>
    [HttpDelete("api/profile/documents/{kind}")]
    public async Task<IActionResult> DeleteDocument(DocumentKind kind, CancellationToken cancellationToken)
    {
        await files.DeleteDocumentAsync(User.GetUserId(), kind, cancellationToken);
        return NoContent();
    }

    /// <summary>Downloads one of the signed-in user's documents.</summary>
    [HttpGet("api/profile/documents/{kind}/file")]
    public async Task<IActionResult> GetDocument(DocumentKind kind, CancellationToken cancellationToken) =>
        Send(await files.GetMyDocumentAsync(User.GetUserId(), kind, cancellationToken), inline: false);

    /// <summary>A member's documents (Manager only).</summary>
    [HttpGet("api/messes/{messId:guid}/members/{memberId:guid}/documents")]
    public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> ListMemberDocuments(
        Guid messId,
        Guid memberId,
        CancellationToken cancellationToken) =>
        Ok(await files.ListMemberDocumentsAsync(User.GetUserId(), messId, memberId, cancellationToken));

    /// <summary>Downloads a member's document (Manager only).</summary>
    [HttpGet("api/messes/{messId:guid}/members/{memberId:guid}/documents/{kind}/file")]
    public async Task<IActionResult> GetMemberDocument(
        Guid messId,
        Guid memberId,
        DocumentKind kind,
        CancellationToken cancellationToken) =>
        Send(await files.GetMemberDocumentAsync(User.GetUserId(), messId, memberId, kind, cancellationToken), inline: false);

    /// <summary>Streams a file; private files are never cached by shared caches.</summary>
    private FileStreamResult Send(FileDownload download, bool inline)
    {
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return inline
            ? File(download.Content, download.ContentType)
            : File(download.Content, download.ContentType, download.FileName);
    }
}
