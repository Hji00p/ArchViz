using ArchViz.Application.Common;
using ArchViz.Application.Orders;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

/// <summary>
/// The active visualizer starts a scene with an approved plan (Ready → InProgress).
/// The first started scene also moves the order from InPlanning to InProgress.
/// </summary>
public sealed class StartSceneWorkHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    ISceneAssignmentRepository assignments,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int sceneId,
        string visualizerId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var orderId = await scenes.GetOrderIdAsync(sceneId, cancellationToken);
        var order = orderId is null
            ? null
            : await orders.GetForUpdateAsync(orderId.Value, cancellationToken);
        var scene = order is null
            ? null
            : await scenes.GetForUpdateAsync(order.Id, sceneId, cancellationToken);

        if (order is null || scene is null ||
            !await assignments.IsActiveVisualizerAsync(sceneId, visualizerId, cancellationToken))
        {
            return OperationResult.NotFound();
        }

        if (!order.IsActive || scene.Status != SceneStatus.Ready)
        {
            return OperationResult.Conflict(
                "Only a scene with an approved plan in an active order can be started.");
        }

        scene.StartWork();
        order.StartWork();

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return OperationResult.Success();
    }
}
