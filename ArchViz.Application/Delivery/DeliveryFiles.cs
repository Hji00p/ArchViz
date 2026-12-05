using ArchViz.Application.Common;

namespace ArchViz.Application.Delivery;

/// <summary>Shared file steps of the delivery handlers.</summary>
internal static class DeliveryFiles
{
    /// <summary>Opens a stored file, or wraps the bytes of an old upload that lives in the database.</summary>
    public static async Task<FileDownload?> OpenAsync(
        IFileStorage storage, StoredFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return null;
        }

        Stream content = file.StorageKey is not null
            ? await storage.OpenReadAsync(file.StorageKey, cancellationToken)
            : new MemoryStream(file.LegacyContent ?? [], writable: false);

        return new FileDownload(file.FileName, file.ContentType, content);
    }

    /// <summary>
    /// Stores the file first, then runs the database part. If that part fails or refuses,
    /// the stored file is deleted so no orphan files stay on disk.
    /// </summary>
    public static async Task<OperationResult> StoreThenSaveAsync(
        IFileStorage storage,
        FileUpload file,
        Func<string, Task<OperationResult>> saveRecord,
        CancellationToken cancellationToken)
    {
        var key = await storage.SaveAsync(file.Content, file.FileName, cancellationToken);

        OperationResult result;
        try
        {
            result = await saveRecord(key);
        }
        catch
        {
            await storage.DeleteAsync(key, CancellationToken.None);
            throw;
        }

        if (result.Status != OperationStatus.Success)
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }

        return result;
    }

    /// <summary>Rejects renders whose bytes are not a known image format.</summary>
    public static async Task<bool> LooksLikeImageAsync(Stream content, CancellationToken cancellationToken)
    {
        if (!content.CanSeek)
        {
            return true;
        }

        var header = new byte[16];
        var read = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        content.Position = 0;

        return FilePolicy.HasImageSignature(header.AsSpan(0, read));
    }
}
