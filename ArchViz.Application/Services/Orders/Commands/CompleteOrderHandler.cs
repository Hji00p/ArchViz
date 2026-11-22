using ArchViz.Application.Communication;
using ArchViz.Application.Common;
using ArchViz.Application.Scenes;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Orders;

public sealed class CompleteOrderHandler(
    IOrderRepository orders,
    ISceneQueries scenes,
    Notifier notifier,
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
            orderScenes.Any(scene => !scene.IsFinished) ||
            orderScenes.All(scene => scene.Status == SceneStatus.Cancelled))
        {
            return OperationResult.Conflict("An order can be completed when every scene is closed or cancelled and at least one is closed.");
        }

        order.Complete();

        notifier.Notify(order.ClientId, $"Order \"{order.Title}\" is completed", orderId);
        notifier.Stage();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await notifier.PublishAsync(cancellationToken);

        return OperationResult.Success();
    }
}
