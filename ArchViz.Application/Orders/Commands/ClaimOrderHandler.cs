using ArchViz.Application.Common;
using ArchViz.Application.Communication;
using ArchViz.Domain.Orders;

namespace ArchViz.Application.Orders;

/// <summary>A manager takes a free order from the queue: Submitted → InPlanning.</summary>
public sealed class ClaimOrderHandler(
    IOrderRepository orders,
    Notifier notifier,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, string managerId, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken);
        if (order is null)
        {
            return OperationResult.NotFound();
        }

        if (order.Status != OrderStatus.Submitted || order.ManagerId is not null)
        {
            return OperationResult.Conflict("The order is no longer available to claim.");
        }

        // The conditional UPDATE decides the race between two managers.
        if (!await orders.TryClaimAsync(orderId, managerId, cancellationToken))
        {
            return OperationResult.Conflict("Another manager has just claimed this order.");
        }

        notifier.Notify(order.ClientId, "A manager has taken your order", orderId);
        notifier.Stage();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifier.PublishAsync(cancellationToken);

        return OperationResult.Success();
    }
}
