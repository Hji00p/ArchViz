using ArchViz.Application.Communication;
using ArchViz.Application.Common;
using ArchViz.Application.Delivery;
using ArchViz.Application.Orders;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

public sealed class CloseSceneHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    IDeliveryRepository delivery,
    Notifier notifier,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, int sceneId, string managerId, CancellationToken cancellationToken)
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

        if (!order.IsOpen || scene.Status != SceneStatus.ClientAccepted ||
            !await delivery.HasAcceptedRenderAsync(sceneId, cancellationToken))
        {
            return OperationResult.Conflict("Only a scene with a render accepted by the client can be closed.");
        }

        scene.Close(managerId);

        notifier.Notify(order.ClientId, $"Scene \"{scene.Name}\" is closed", orderId, sceneId);
        notifier.Stage();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await notifier.PublishAsync(cancellationToken);

        return OperationResult.Success();
    }
}
