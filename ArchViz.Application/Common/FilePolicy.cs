namespace ArchViz.Application.Common;

public enum FileKind
{
    /// <summary>Client materials: references, drawings, documents, 3D source files.</summary>
    Attachment,

    /// <summary>Images that the visualizer delivers for review.</summary>
    Render
}

/// <summary>
/// Which files the system accepts. The extension decides the content type that is sent back
/// on download, and render images must also start with the bytes of a real image format.
/// </summary>
public static class FilePolicy
{
    public const long MaxAttachmentBytes = 500L * 1024 * 1024;
    public const long MaxRenderBytes = 100L * 1024 * 1024;
    public const int MaxFileNameLength = 200;

    private static readonly Dictionary<string, string> ImageTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".webp"] = "image/webp",
        [".tif"] = "image/tiff",
        [".tiff"] = "image/tiff",
        [".exr"] = "image/x-exr"
    };

    private static readonly Dictionary<string, string> AttachmentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".zip"] = "application/zip",
        [".rar"] = "application/vnd.rar",
        [".7z"] = "application/x-7z-compressed",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        [".txt"] = "text/plain",
        [".dwg"] = "image/vnd.dwg",
        [".dxf"] = "image/vnd.dxf",
        [".skp"] = "application/octet-stream",
        [".blend"] = "application/octet-stream",
        [".max"] = "application/octet-stream",
        [".fbx"] = "application/octet-stream",
        [".obj"] = "model/obj",
        [".3ds"] = "application/octet-stream",
        [".rvt"] = "application/octet-stream"
    };

    public static long MaxBytes(FileKind kind) =>
        kind == FileKind.Render ? MaxRenderBytes : MaxAttachmentBytes;

    /// <summary>Returns an error message, or null when the file is acceptable.</summary>
    public static string? Validate(FileKind kind, string fileName, long length)
    {
        if (length <= 0 || length > MaxBytes(kind))
        {
            return $"The file must be nonempty and at most {MaxBytes(kind) / (1024 * 1024)} MiB.";
        }

        if (fileName.Length is 0 or > MaxFileNameLength || fileName.Any(char.IsControl))
        {
            return $"The file name must have 1 to {MaxFileNameLength} printable characters.";
        }

        if (TryGetContentType(kind, fileName) is null)
        {
            var allowed = string.Join(", ", AllowedExtensions(kind));
            return $"This file type is not allowed. Allowed types: {allowed}.";
        }

        return null;
    }

    /// <summary>Checks the first bytes of a render so a renamed non-image file is rejected.</summary>
    public static bool HasImageSignature(ReadOnlySpan<byte> header)
    {
        return header.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47 }) ||   // PNG
               header.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }) ||         // JPEG
               header.StartsWith(new byte[] { 0x49, 0x49, 0x2A, 0x00 }) ||   // TIFF, little-endian
               header.StartsWith(new byte[] { 0x4D, 0x4D, 0x00, 0x2A }) ||   // TIFF, big-endian
               header.StartsWith(new byte[] { 0x76, 0x2F, 0x31, 0x01 }) ||   // OpenEXR
               (header.Length >= 12 &&
                header[..4].SequenceEqual("RIFF"u8) &&
                header[8..12].SequenceEqual("WEBP"u8));                      // WebP
    }

    public static string? TryGetContentType(FileKind kind, string fileName)
    {
        var extension = Path.GetExtension(fileName);
        if (ImageTypes.TryGetValue(extension, out var imageType))
        {
            return imageType;
        }

        return kind == FileKind.Attachment && AttachmentTypes.TryGetValue(extension, out var type)
            ? type
            : null;
    }

    private static IEnumerable<string> AllowedExtensions(FileKind kind) =>
        kind == FileKind.Render
            ? ImageTypes.Keys
            : ImageTypes.Keys.Concat(AttachmentTypes.Keys);
}
