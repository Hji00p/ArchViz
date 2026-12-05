using ArchViz.Application.Common;

namespace ArchViz.Application.Delivery;

/// <summary>
/// Manager and active visualizer see every render version and revision request.
/// The client sees only published renders and its own (non-internal) requests.
/// </summary>
public sealed class GetRendersHandler(SceneAccess access, IDeliveryRepository delivery, IFileStorage storage)
{
    public async Task<IReadOnlyList<RenderResponse>?> ListAsync(
        int orderId, int sceneId, string userId, CancellationToken cancellationToken)
    {
        var viewer = await access.ResolveAsync(orderId, sceneId, userId, cancellationToken);
        if (viewer == SceneViewer.None)
        {
            return null;
        }

        return await delivery.ListRendersAsync(
            sceneId, publishedOnly: !viewer.IsInternal(), cancellationToken);
    }

    public async Task<FileDownload?> DownloadAsync(
        int orderId, int sceneId, int renderId, string userId, CancellationToken cancellationToken)
    {
        var viewer = await access.ResolveAsync(orderId, sceneId, userId, cancellationToken);
        if (viewer == SceneViewer.None)
        {
            return null;
        }

        var file = await delivery.GetRenderFileAsync(
            sceneId, renderId, publishedOnly: !viewer.IsInternal(), cancellationToken);
        return await DeliveryFiles.OpenAsync(storage, file, cancellationToken);
    }

    public async Task<IReadOnlyList<RevisionResponse>?> ListRevisionsAsync(
        int orderId, int sceneId, string userId, CancellationToken cancellationToken)
    {
        var viewer = await access.ResolveAsync(orderId, sceneId, userId, cancellationToken);
        if (viewer == SceneViewer.None)
        {
            return null;
        }

        var isInternal = viewer.IsInternal();
        return await delivery.ListRevisionsAsync(
            sceneId,
            includeInternal: isInternal,
            publishedRendersOnly: !isInternal,
            cancellationToken);
    }
}
