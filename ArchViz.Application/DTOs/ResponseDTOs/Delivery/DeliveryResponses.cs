namespace ArchViz.Application.Delivery;

public sealed record DeliveryFile(string Name, byte[] Content);

public sealed record AttachmentResponse(int Id, string FileName, DateTimeOffset UploadedAt);

public sealed record RenderResponse(
    int Id, int VersionNumber, string FileName,
    string Status, DateTimeOffset UploadedAt, DateTimeOffset? PublishedAt);

public sealed record RevisionResponse(
    int Id, int RenderVersionId, string Comment,
    bool IsInternal, string? Classification, string? ClassificationReason,
    DateTimeOffset CreatedAt);
