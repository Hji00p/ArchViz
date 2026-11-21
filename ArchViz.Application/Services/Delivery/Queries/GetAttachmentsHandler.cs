using ArchViz.Application.Orders;

namespace ArchViz.Application.Delivery;

/// <summary>Order materials are visible to the order client and its current manager.</summary>
public sealed class GetAttachmentsHandler(IOrderRepository orders, IDeliveryRepository delivery)
{
    public async Task<IReadOnlyList<AttachmentResponse>?> ListAsync(
        int orderId, string userId, CancellationToken cancellationToken)
    {
        return await CanReadAsync(orderId, userId, cancellationToken)
            ? await delivery.ListAttachmentsAsync(orderId, cancellationToken)
            : null;
    }

    public async Task<DeliveryFile?> DownloadAsync(
        int orderId, int attachmentId, string userId, CancellationToken cancellationToken)
    {
        return await CanReadAsync(orderId, userId, cancellationToken)
            ? await delivery.GetAttachmentFileAsync(orderId, attachmentId, cancellationToken)
            : null;
    }

    private async Task<bool> CanReadAsync(int orderId, string userId, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken);
        return order is not null && (order.IsOwnedBy(userId) || order.IsManagedBy(userId));
    }
}
