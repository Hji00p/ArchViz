using ArchViz.Application.Common;
using ArchViz.Application.Scenes;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Orders;

public sealed class CompleteOrderHandler(
    IOrderRepository orders,
    ISceneQueries scenes,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, string managerId, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        // Every scene change locks the order first, so scene statuses cannot change
        // while this lock is held.
        var order = await orders.GetForUpdateAsync(orderId, cancellationToken);
        if (order is null || !order.IsManagedBy(managerId))
        {
            return OperationResult.NotFound();
        }

        var orderScenes = await scenes.GetByOrderIdAsync(orderId, cancellationToken);
        if (!order.IsActive || orderScenes.Count == 0 ||
            orderScenes.Any(scene => scene.Status != SceneStatus.Closed))
        {
            return OperationResult.Conflict("An order can be completed only when all of its scenes are closed.");
        }

        order.Complete();

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return OperationResult.Success();
    }
}
