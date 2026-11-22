using ArchViz.Application.Communication;
using ArchViz.Application.Common;
using ArchViz.Domain.Orders;

namespace ArchViz.Application.Orders;

/// <summary>
/// A transfer is decided by the target manager; a cancellation by the order's manager.
/// Accepting a cancellation also rejects pending transfers of that order.
/// </summary>
public sealed class DecideOrderRequestHandler(
    IOrderRepository orders,
    IOrderWorkflowRepository workflow,
    Notifier notifier,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int requestId, string userId, bool accept, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        // Lock the order before loading the request, so the request is read
        // after any concurrent decision on the same order has finished.
        var orderId = await workflow.GetOrderIdAsync(requestId, cancellationToken);
        var order = orderId is null
            ? null
            : await orders.GetForUpdateAsync(orderId.Value, cancellationToken);
        var request = order is null
            ? null
            : await workflow.GetByIdAsync(requestId, cancellationToken);

        if (order is null || request is null)
        {
            return OperationResult.NotFound();
        }

        var decidedBy = request.Kind == OrderActionKind.Transfer
            ? request.TargetManagerId
            : order.ManagerId;

        if (decidedBy != userId)
        {
            return OperationResult.NotFound();
        }

        if (!order.IsOpen || request.Status != OrderActionStatus.Pending ||
            (request.Kind == OrderActionKind.Transfer && order.ManagerId != request.RequestedById))
        {
            return OperationResult.Conflict("This request can no longer be decided.");
        }

        if (accept)
        {
            await ApplyAsync(order, request, userId, cancellationToken);
        }

        request.Decide(userId, accept);

        notifier.Notify(request.RequestedById, $"Your {request.Kind.ToString().ToLowerInvariant()} request for order \"{order.Title}\" was {(accept ? "accepted" : "rejected")}", order.Id);
        notifier.Stage();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await notifier.PublishAsync(cancellationToken);

        return OperationResult.Success();
    }

    private async Task ApplyAsync(
        Order order, OrderActionRequest request, string userId, CancellationToken cancellationToken)
    {
        if (request.Kind == OrderActionKind.Transfer)
        {
            order.TransferTo(userId);
            return;
        }

        order.Cancel();

        var pendingTransfers = await workflow.GetPendingAsync(
            order.Id, OrderActionKind.Transfer, cancellationToken);

        foreach (var transfer in pendingTransfers)
        {
            transfer.Decide(userId, accept: false);
        }
    }
}
