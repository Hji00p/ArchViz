namespace ArchViz.Domain.Orders;

public sealed class Attachment
{
    public int Id { get; private set; }
    public int OrderId { get; private set; }
    public string UploadedById { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = "application/octet-stream";
    public long SizeBytes { get; private set; }

    /// <summary>Key of the file in the file storage.</summary>
    public string? StorageKey { get; private set; }

    /// <summary>Bytes of files uploaded before the file storage existed. New files leave it null.</summary>
    public byte[]? Content { get; private set; }

    public DateTimeOffset UploadedAt { get; private set; }

    private Attachment() { }

    public Attachment(
        int orderId, string userId, string fileName, string contentType, long sizeBytes, string storageKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(storageKey);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sizeBytes);

        OrderId = orderId;
        UploadedById = userId;
        FileName = fileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        StorageKey = storageKey;
        UploadedAt = DateTimeOffset.UtcNow;
    }
}
