using ArchViz.Application.Common;
using ArchViz.Application.Orders;
using ArchViz.Domain.Orders;

namespace ArchViz.Application.Delivery;

public sealed class AddAttachmentHandler(
    IOrderRepository orders,
    IDeliveryRepository delivery,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, string clientId, DeliveryFile file, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var order = await orders.GetForUpdateAsync(orderId, cancellationToken);
        if (order is null || !order.IsOwnedBy(clientId))
        {
            return OperationResult.NotFound();
        }

        if (!order.IsOpen)
        {
            return OperationResult.Conflict("Files cannot be added to a completed or cancelled order.");
        }

        var attachment = new Attachment(orderId, clientId, file.Name, file.Content);
        delivery.AddAttachment(attachment);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return OperationResult.Success(attachment.Id);
    }
}
