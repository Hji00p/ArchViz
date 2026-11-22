namespace ArchViz.Application.Delivery;

/// <summary>A file received over HTTP. The handler reads the stream once and stores it.</summary>
public sealed record FileUpload(string FileName, long Length, Stream Content);

/// <summary>A file to send back. The API disposes the stream after the response.</summary>
public sealed record FileDownload(string FileName, string ContentType, Stream Content);

/// <summary>Where a file lives: in the file storage, or (for old uploads) in the database.</summary>
public sealed record StoredFile(
    string FileName, string ContentType, string? StorageKey, byte[]? LegacyContent);

public sealed record AttachmentResponse(
    int Id, string FileName, string ContentType, long SizeBytes, DateTimeOffset UploadedAt);

public sealed record RenderResponse(
    int Id, int VersionNumber, string FileName, string ContentType, long SizeBytes,
    string Status, DateTimeOffset UploadedAt, DateTimeOffset? PublishedAt);

public sealed record RevisionResponse(
    int Id, int RenderVersionId, string Comment,
    bool IsInternal, string? Classification, string? ClassificationReason,
    int? ResolvedByRenderVersionId, DateTimeOffset CreatedAt);
