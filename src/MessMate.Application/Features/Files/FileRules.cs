using MessMate.Domain.Common;

namespace MessMate.Application.Features.Files;

/// <summary>
/// Which files may be uploaded. The type is read from the file's first bytes, not from its name or the
/// browser's content type, so a renamed program cannot pass as a picture.
/// </summary>
public static class FileRules
{
    /// <summary>Largest allowed upload: 5 MB.</summary>
    public const long MaxBytes = 5 * 1024 * 1024;

    /// <summary>Bytes needed to recognise every allowed type.</summary>
    internal const int HeaderLength = 12;

    /// <summary>A recognised file type.</summary>
    internal sealed record FileType(string ContentType, string Extension);

    private static readonly FileType Jpeg = new("image/jpeg", ".jpg");
    private static readonly FileType Png = new("image/png", ".png");
    private static readonly FileType Webp = new("image/webp", ".webp");
    private static readonly FileType Pdf = new("application/pdf", ".pdf");

    /// <summary>Checks a profile photo: JPG, PNG or WebP, at most 5 MB.</summary>
    /// <exception cref="DomainException">When the file is empty, too big or not an allowed picture.</exception>
    internal static FileType CheckPhoto(ReadOnlySpan<byte> header, long length)
    {
        CheckSize(length);
        var type = Detect(header);
        return type is not null && type != Pdf
            ? type
            : throw new DomainException("The photo must be a JPG, PNG or WebP picture.");
    }

    /// <summary>Checks an identity document: JPG, PNG or PDF, at most 5 MB.</summary>
    /// <exception cref="DomainException">When the file is empty, too big or not an allowed type.</exception>
    internal static FileType CheckDocument(ReadOnlySpan<byte> header, long length)
    {
        CheckSize(length);
        var type = Detect(header);
        return type is not null && type != Webp
            ? type
            : throw new DomainException("The document must be a JPG, PNG or PDF file.");
    }

    private static void CheckSize(long length)
    {
        if (length <= 0)
        {
            throw new DomainException("The file is empty.");
        }

        if (length > MaxBytes)
        {
            throw new DomainException("The file is too big. The limit is 5 MB.");
        }
    }

    private static FileType? Detect(ReadOnlySpan<byte> h)
    {
        if (h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF)
        {
            return Jpeg;
        }

        if (h.Length >= 8 && h[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return Png;
        }

        if (h.Length >= 12 && h[..4].SequenceEqual("RIFF"u8) && h[8..12].SequenceEqual("WEBP"u8))
        {
            return Webp;
        }

        return h.Length >= 5 && h[..5].SequenceEqual("%PDF-"u8) ? Pdf : null;
    }
}
