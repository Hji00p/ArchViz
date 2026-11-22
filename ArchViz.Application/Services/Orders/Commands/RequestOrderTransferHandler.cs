using ArchViz.Application.Communication;
using ArchViz.Application.Common;
using ArchViz.Application.Users;
using ArchViz.Domain.Orders;

namespace ArchViz.Application.Orders;

/// <summary>The current manager offers the order to another manager, who must accept it.</summary>
public sealed class RequestOrderTransferHandler(
    IOrderRepository orders,
    IOrderWorkflowRepository workflow,
    IUserDirectory users,
    Notifier notifier,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, string managerId, string targetManagerId, string reason,
        CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var order = await orders.GetForUpdateAsync(orderId, cancellationToken);
        if (order is null || !order.IsManagedBy(managerId))
        {
            return OperationResult.NotFound();
        }

        if (!order.IsOpen || managerId == targetManagerId)
        {
            return OperationResult.Conflict("The order cannot be transferred to this user.");
        }

        if (await workflow.HasPendingAsync(orderId, OrderActionKind.Transfer, cancellationToken))
        {
            return OperationResult.Conflict("A transfer request for this order is already pending.");
        }

        if (!await users.IsInRoleAsync(targetManagerId, "Manager"))
        {
            return OperationResult.Conflict("The target user is not a manager.");
        }

        var request = new OrderActionRequest(
            orderId, OrderActionKind.Transfer, managerId, reason, targetManagerId);
        workflow.Add(request);

        notifier.Notify(targetManagerId, $"You were offered order \"{order.Title}\"", orderId);
        notifier.Stage();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await notifier.PublishAsync(cancellationToken);

        return OperationResult.Success(request.Id);
    }
}
