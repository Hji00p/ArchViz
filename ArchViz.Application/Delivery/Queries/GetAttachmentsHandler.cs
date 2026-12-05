using ArchViz.Application.Common;
using ArchViz.Application.Orders;
using ArchViz.Application.Scenes;

namespace ArchViz.Application.Delivery;

/// <summary>
/// Order materials are visible to the order client, its current manager, and every
/// visualizer who actively works on a scene of the order.
/// </summary>
public sealed class GetAttachmentsHandler(
    IOrderRepository orders,
    ISceneAssignmentRepository assignments,
    IDeliveryRepository delivery,
    IFileStorage storage)
{
    public async Task<IReadOnlyList<AttachmentResponse>?> ListAsync(
        int orderId, string userId, CancellationToken cancellationToken)
    {
        return await CanReadAsync(orderId, userId, cancellationToken)
            ? await delivery.ListAttachmentsAsync(orderId, cancellationToken)
            : null;
    }

    public async Task<FileDownload?> DownloadAsync(
        int orderId, int attachmentId, string userId, CancellationToken cancellationToken)
    {
        if (!await CanReadAsync(orderId, userId, cancellationToken))
        {
            return null;
        }

        var file = await delivery.GetAttachmentFileAsync(orderId, attachmentId, cancellationToken);
        return await DeliveryFiles.OpenAsync(storage, file, cancellationToken);
    }

    private async Task<bool> CanReadAsync(int orderId, string userId, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken);
        if (order is null)
        {
            return false;
        }

        return order.IsOwnedBy(userId) ||
               order.IsManagedBy(userId) ||
               await assignments.IsActiveVisualizerInOrderAsync(orderId, userId, cancellationToken);
    }
}
