using ArchViz.Application.Delivery;
using ArchViz.Domain.Orders;
using ArchViz.Domain.Scenes;
using Microsoft.EntityFrameworkCore;

namespace ArchViz.Infrastructure.Persistence;

public sealed class DeliveryRepository(ArchVizDbContext db) : IDeliveryRepository
{
    public void AddAttachment(Attachment attachment) => db.Attachments.Add(attachment);

    public async Task<IReadOnlyList<AttachmentResponse>> ListAttachmentsAsync(
        int orderId, CancellationToken cancellationToken)
    {
        return await db.Attachments
            .Where(file => file.OrderId == orderId)
            .OrderByDescending(file => file.Id)
            .Select(file => new AttachmentResponse(
                file.Id, file.FileName, file.ContentType, file.SizeBytes, file.UploadedAt))
            .ToListAsync(cancellationToken);
    }

    public Task<StoredFile?> GetAttachmentFileAsync(
        int orderId, int attachmentId, CancellationToken cancellationToken)
    {
        return db.Attachments
            .Where(file => file.OrderId == orderId && file.Id == attachmentId)
            .Select(file => new StoredFile(
                file.FileName, file.ContentType, file.StorageKey,
                file.StorageKey == null ? file.Content : null))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public void AddRender(RenderVersion render) => db.RenderVersions.Add(render);

    public async Task<int> GetNextRenderVersionAsync(int sceneId, CancellationToken cancellationToken)
    {
        var last = await Renders(sceneId)
            .MaxAsync(render => (int?)render.VersionNumber, cancellationToken);

        return (last ?? 0) + 1;
    }

    public Task<RenderVersion?> GetRenderAsync(
        int sceneId, int renderId, CancellationToken cancellationToken)
    {
        return Renders(sceneId).SingleOrDefaultAsync(render => render.Id == renderId, cancellationToken);
    }

    public async Task<IReadOnlyList<RenderResponse>> ListRendersAsync(
        int sceneId, bool publishedOnly, CancellationToken cancellationToken)
    {
        var rows = await Renders(sceneId, publishedOnly)
            .OrderByDescending(render => render.VersionNumber)
            .Select(render => new
            {
                render.Id, render.VersionNumber, render.FileName, render.ContentType, render.SizeBytes,
                render.Status, render.UploadedAt, render.PublishedAt
            })
            .ToListAsync(cancellationToken);

        return rows.Select(render => new RenderResponse(
                render.Id, render.VersionNumber, render.FileName, render.ContentType, render.SizeBytes,
                render.Status.ToString(), render.UploadedAt, render.PublishedAt))
            .ToArray();
    }

    public Task<StoredFile?> GetRenderFileAsync(
        int sceneId, int renderId, bool publishedOnly, CancellationToken cancellationToken)
    {
        return Renders(sceneId, publishedOnly)
            .Where(render => render.Id == renderId)
            .Select(render => new StoredFile(
                render.FileName, render.ContentType, render.StorageKey,
                render.StorageKey == null ? render.Content : null))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<bool> HasAcceptedRenderAsync(int sceneId, CancellationToken cancellationToken)
    {
        return Renders(sceneId).AnyAsync(
            render => render.Status == RenderStatus.Accepted, cancellationToken);
    }

    public void AddRevision(RevisionRequest revision) => db.RevisionRequests.Add(revision);

    public Task<RevisionRequest?> GetRevisionAsync(
        int sceneId, int revisionId, CancellationToken cancellationToken)
    {
        return db.RevisionRequests.SingleOrDefaultAsync(
            revision => revision.Id == revisionId &&
                db.RenderVersions.Any(render =>
                    render.Id == revision.RenderVersionId && render.SceneId == sceneId),
            cancellationToken);
    }

    public Task<bool> HasUnclassifiedClientRevisionAsync(
        int sceneId, CancellationToken cancellationToken)
    {
        return db.RevisionRequests.AnyAsync(
            revision => !revision.IsInternal && revision.Classification == null &&
                db.RenderVersions.Any(render =>
                    render.Id == revision.RenderVersionId && render.SceneId == sceneId),
            cancellationToken);
    }

    public async Task<IReadOnlyList<RevisionRequest>> GetRevisionsAwaitingRenderAsync(
        int sceneId, CancellationToken cancellationToken)
    {
        return await db.RevisionRequests
            .Where(revision =>
                revision.ResolvedByRenderVersionId == null &&
                (revision.IsInternal || revision.Classification == RevisionClassification.Correction) &&
                db.RenderVersions.Any(render =>
                    render.Id == revision.RenderVersionId && render.SceneId == sceneId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RevisionResponse>> ListRevisionsAsync(
        int sceneId, bool includeInternal, bool publishedRendersOnly,
        CancellationToken cancellationToken)
    {
        var rows = await db.RevisionRequests
            .Where(revision =>
                db.RenderVersions.Any(render =>
                    render.Id == revision.RenderVersionId &&
                    render.SceneId == sceneId &&
                    (!publishedRendersOnly || render.PublishedAt != null)) &&
                (includeInternal || !revision.IsInternal))
            .OrderByDescending(revision => revision.Id)
            .Select(revision => new
            {
                revision.Id, revision.RenderVersionId, revision.Comment,
                revision.IsInternal, revision.Classification,
                revision.ClassificationReason, revision.ResolvedByRenderVersionId, revision.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return rows.Select(revision => new RevisionResponse(
                revision.Id, revision.RenderVersionId, revision.Comment,
                revision.IsInternal, revision.Classification?.ToString(),
                revision.ClassificationReason, revision.ResolvedByRenderVersionId, revision.CreatedAt))
            .ToArray();
    }

    private IQueryable<RenderVersion> Renders(int sceneId, bool publishedOnly = false) =>
        db.RenderVersions.Where(render =>
            render.SceneId == sceneId && (!publishedOnly || render.PublishedAt != null));
}
