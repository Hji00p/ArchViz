using ArchViz.Application.Communication;
using ArchViz.Application.Common;
using ArchViz.Domain.Orders;

namespace ArchViz.Application.Orders;

/// <summary>
/// The client asks to cancel the order. An order that no manager has claimed yet
/// is cancelled at once; otherwise the responsible manager decides.
/// </summary>
public sealed class RequestOrderCancellationHandler(
    IOrderRepository orders,
    IOrderWorkflowRepository workflow,
    Notifier notifier,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, string clientId, string reason, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var order = await orders.GetForUpdateAsync(orderId, cancellationToken);
        if (order is null || !order.IsOwnedBy(clientId))
        {
            return OperationResult.NotFound();
        }

        if (!order.IsOpen)
        {
            return OperationResult.Conflict("The order is already completed or cancelled.");
        }

        if (await workflow.HasPendingAsync(orderId, OrderActionKind.Cancellation, cancellationToken))
        {
            return OperationResult.Conflict("A cancellation request for this order is already pending.");
        }

        var request = new OrderActionRequest(
            orderId, OrderActionKind.Cancellation, clientId, reason);

        if (order.ManagerId is null)
        {
            order.Cancel();
            request.Decide(clientId, accept: true);
        }

        workflow.Add(request);

        notifier.Notify(order.ManagerId, $"The client asks to cancel order \"{order.Title}\"", orderId);
        notifier.Stage();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await notifier.PublishAsync(cancellationToken);

        return OperationResult.Success(request.Id);
    }
}
