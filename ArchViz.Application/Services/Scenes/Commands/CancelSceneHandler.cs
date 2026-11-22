using ArchViz.Application.Common;
using ArchViz.Application.Communication;
using ArchViz.Application.Orders;

namespace ArchViz.Application.Scenes;

/// <summary>
/// The manager removes a scene that is no longer needed. Its active assignment ends,
/// history stays, and the order can be completed without it.
/// </summary>
public sealed class CancelSceneHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    ISceneAssignmentRepository assignments,
    Notifier notifier,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, int sceneId, string managerId, string reason,
        CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var order = await orders.GetForUpdateAsync(orderId, cancellationToken);
        if (order is null || !order.IsManagedBy(managerId))
        {
            return OperationResult.NotFound();
        }

        var scene = await scenes.GetForUpdateAsync(orderId, sceneId, cancellationToken);
        if (scene is null)
        {
            return OperationResult.NotFound();
        }

        if (!order.IsOpen || scene.IsFinished)
        {
            return OperationResult.Conflict("Only an unfinished scene of an open order can be cancelled.");
        }

        var assignment = await assignments.GetActiveAsync(sceneId, cancellationToken);
        if (assignment is not null)
        {
            assignment.End(managerId, $"Scene cancelled: {reason}");
            notifier.Notify(assignment.VisualizerId, $"Scene \"{scene.Name}\" was cancelled", orderId, sceneId);
        }

        scene.Cancel(managerId, reason);
        notifier.Notify(order.ClientId, $"Scene \"{scene.Name}\" was cancelled", orderId, sceneId);
        notifier.Stage();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifier.PublishAsync(cancellationToken);

        return OperationResult.Success();
    }
}
