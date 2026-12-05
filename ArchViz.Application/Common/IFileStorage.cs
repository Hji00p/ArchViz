namespace ArchViz.Application.Common;

/// <summary>
/// Stores file bytes outside the database. The database keeps only the returned key,
/// so the storage can later move from a local disk to S3 or Azure Blob without
/// changing the handlers.
/// </summary>
public interface IFileStorage
{
    /// <summary>Copies the stream into storage and returns a new unique key.</summary>
    Task<string> SaveAsync(Stream content, string fileName, CancellationToken cancellationToken);

    /// <summary>Opens the stored file for reading. The caller disposes the stream.</summary>
    Task<Stream> OpenReadAsync(string key, CancellationToken cancellationToken);

    /// <summary>Deletes the file if it exists; used to clean up after a failed upload.</summary>
    Task DeleteAsync(string key, CancellationToken cancellationToken);
}
