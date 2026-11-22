using ArchViz.Domain.Orders;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Delivery;

/// <summary>
/// Data access for attachments, renders, and revision requests.
/// Business rules live in the delivery handlers. Add methods only stage
/// entities; <see cref="Common.IUnitOfWork"/> saves them.
/// </summary>
public interface IDeliveryRepository
{
    void AddAttachment(Attachment attachment);

    Task<IReadOnlyList<AttachmentResponse>> ListAttachmentsAsync(
        int orderId, CancellationToken cancellationToken);

    Task<StoredFile?> GetAttachmentFileAsync(
        int orderId, int attachmentId, CancellationToken cancellationToken);

    void AddRender(RenderVersion render);

    Task<int> GetNextRenderVersionAsync(int sceneId, CancellationToken cancellationToken);

    /// <summary>Returns a tracked render so that status changes are saved.</summary>
    Task<RenderVersion?> GetRenderAsync(
        int sceneId, int renderId, CancellationToken cancellationToken);

    Task<IReadOnlyList<RenderResponse>> ListRendersAsync(
        int sceneId, bool publishedOnly, CancellationToken cancellationToken);

    Task<StoredFile?> GetRenderFileAsync(
        int sceneId, int renderId, bool publishedOnly, CancellationToken cancellationToken);

    Task<bool> HasAcceptedRenderAsync(int sceneId, CancellationToken cancellationToken);

    void AddRevision(RevisionRequest revision);

    /// <summary>Returns a tracked revision request so that classification is saved.</summary>
    Task<RevisionRequest?> GetRevisionAsync(
        int sceneId, int revisionId, CancellationToken cancellationToken);

    Task<bool> HasUnclassifiedClientRevisionAsync(
        int sceneId, CancellationToken cancellationToken);

    /// <summary>Tracked requests of the scene that the next render should resolve.</summary>
    Task<IReadOnlyList<RevisionRequest>> GetRevisionsAwaitingRenderAsync(
        int sceneId, CancellationToken cancellationToken);

    Task<IReadOnlyList<RevisionResponse>> ListRevisionsAsync(
        int sceneId, bool includeInternal, bool publishedRendersOnly,
        CancellationToken cancellationToken);
}
