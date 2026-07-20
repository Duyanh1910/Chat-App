using System.IO.Compression;
using System.Text;

namespace ChatApp.WebApi.Endpoints.Messages;

public static class MessageAttachmentPolicy
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024;
    public const int MaxAttachmentCount = 10;
    public const long MaxRequestBodySizeBytes = MaxFileSizeBytes * MaxAttachmentCount + 1024 * 1024;

    private static readonly IReadOnlyDictionary<string, FileTypeDefinition> AllowedTypes =
        new Dictionary<string, FileTypeDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            ["image/jpeg"] = new(".jpg", [".jpg", ".jpeg"], SignatureKind.Jpeg),
            ["image/png"] = new(".png", [".png"], SignatureKind.Png),
            ["image/gif"] = new(".gif", [".gif"], SignatureKind.Gif),
            ["image/webp"] = new(".webp", [".webp"], SignatureKind.WebP),
            ["application/pdf"] = new(".pdf", [".pdf"], SignatureKind.Pdf),
            ["application/msword"] = new(".doc", [".doc"], SignatureKind.Ole),
            ["application/vnd.ms-excel"] = new(".xls", [".xls"], SignatureKind.Ole),
            ["application/vnd.ms-powerpoint"] = new(".ppt", [".ppt"], SignatureKind.Ole),
            ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"] =
                new(".docx", [".docx"], SignatureKind.Docx),
            ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"] =
                new(".xlsx", [".xlsx"], SignatureKind.Xlsx),
            ["application/vnd.openxmlformats-officedocument.presentationml.presentation"] =
                new(".pptx", [".pptx"], SignatureKind.Pptx),
            ["text/plain"] = new(".txt", [".txt"], SignatureKind.Text),
            ["text/csv"] = new(".csv", [".csv"], SignatureKind.Text),
            ["application/rtf"] = new(".rtf", [".rtf"], SignatureKind.Rtf)
        };

    public static bool TryValidate(IFormFile file, out string error)
    {
        if (file.Length <= 0)
        {
            error = "The attachment must not be empty.";
            return false;
        }

        if (file.Length > MaxFileSizeBytes)
        {
            error = "Each attachment must be smaller than or equal 10 MiB.";
            return false;
        }

        var contentType = NormalizeContentType(file.ContentType);
        if (!AllowedTypes.TryGetValue(contentType, out var definition))
        {
            error = "The attachment content type is not allowed.";
            return false;
        }

        var fileName = Path.GetFileName(file.FileName);
        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName.Length > Domain.Entities.MessageAttachment.FileNameMaxLength)
        {
            error = "The attachment file name is invalid.";
            return false;
        }

        var extension = Path.GetExtension(fileName);
        if (!definition.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            error = "The attachment extension does not match its content type.";
            return false;
        }

        if (!HasExpectedSignature(file, definition.Signature))
        {
            error = "The attachment content does not match its declared content type.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    public static string GetCanonicalExtension(string contentType)
    {
        var normalizedContentType = NormalizeContentType(contentType);
        return AllowedTypes.TryGetValue(normalizedContentType, out var definition)
            ? definition.CanonicalExtension
            : throw new InvalidOperationException("The content type has not been validated.");
    }

    public static string NormalizeContentType(string contentType)
    {
        return contentType.Split(';', 2)[0].Trim().ToLowerInvariant();
    }

    private static bool HasExpectedSignature(IFormFile file, SignatureKind signature)
    {
        try
        {
            using var stream = file.OpenReadStream();
            return signature switch
            {
                SignatureKind.Jpeg => StartsWith(stream, [0xFF, 0xD8, 0xFF]),
                SignatureKind.Png => StartsWith(stream, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
                SignatureKind.Gif => StartsWithAnyAscii(stream, "GIF87a", "GIF89a"),
                SignatureKind.WebP => IsWebP(stream),
                SignatureKind.Pdf => ContainsAsciiPrefix(stream, "%PDF-", 1024),
                SignatureKind.Ole => StartsWith(stream, [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1]),
                SignatureKind.Docx => IsOpenXml(stream, "word/"),
                SignatureKind.Xlsx => IsOpenXml(stream, "xl/"),
                SignatureKind.Pptx => IsOpenXml(stream, "ppt/"),
                SignatureKind.Text => IsUtf8Text(stream),
                SignatureKind.Rtf => StartsWithAscii(stream, "{\\rtf"),
                _ => false
            };
        }
        catch (InvalidDataException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static bool StartsWith(Stream stream, ReadOnlySpan<byte> signature)
    {
        Span<byte> buffer = stackalloc byte[signature.Length];
        return stream.Read(buffer) == buffer.Length && buffer.SequenceEqual(signature);
    }

    private static bool StartsWithAscii(Stream stream, string signature)
    {
        return StartsWith(stream, Encoding.ASCII.GetBytes(signature));
    }

    private static bool StartsWithAnyAscii(Stream stream, params string[] signatures)
    {
        foreach (var signature in signatures)
        {
            stream.Position = 0;
            if (StartsWithAscii(stream, signature))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWebP(Stream stream)
    {
        Span<byte> header = stackalloc byte[12];
        return stream.Read(header) == header.Length &&
               header[..4].SequenceEqual("RIFF"u8) &&
               header[8..].SequenceEqual("WEBP"u8);
    }

    private static bool ContainsAsciiPrefix(Stream stream, string signature, int maxBytes)
    {
        var buffer = new byte[Math.Min(maxBytes, checked((int)Math.Min(stream.Length, maxBytes)))];
        var bytesRead = stream.Read(buffer);
        return Encoding.ASCII.GetString(buffer, 0, bytesRead)
            .Contains(signature, StringComparison.Ordinal);
    }

    private static bool IsOpenXml(Stream stream, string requiredDirectory)
    {
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        return archive.Entries.Any(entry =>
            entry.FullName.StartsWith(requiredDirectory, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsUtf8Text(Stream stream)
    {
        var length = checked((int)Math.Min(stream.Length, 8192));
        var buffer = new byte[length];
        var bytesRead = stream.Read(buffer, 0, buffer.Length);

        if (buffer.AsSpan(0, bytesRead).Contains((byte)0))
        {
            return false;
        }

        try
        {
            _ = new UTF8Encoding(false, true).GetString(buffer, 0, bytesRead);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    private sealed record FileTypeDefinition(
        string CanonicalExtension,
        IReadOnlyCollection<string> AllowedExtensions,
        SignatureKind Signature);

    private enum SignatureKind
    {
        Jpeg,
        Png,
        Gif,
        WebP,
        Pdf,
        Ole,
        Docx,
        Xlsx,
        Pptx,
        Text,
        Rtf
    }
}
