using ArchViz.Application.Common;
using ArchViz.Application.Orders;
using ArchViz.Application.Scenes;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Delivery;

public sealed class AddRenderHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    ISceneAssignmentRepository assignments,
    IDeliveryRepository delivery,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, int sceneId, string visualizerId, DeliveryFile file,
        CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var order = await orders.GetForUpdateAsync(orderId, cancellationToken);
        var scene = order is null
            ? null
            : await scenes.GetForUpdateAsync(orderId, sceneId, cancellationToken);

        if (order is null || scene is null ||
            !await assignments.IsActiveVisualizerAsync(sceneId, visualizerId, cancellationToken))
        {
            return OperationResult.NotFound();
        }

        if (!order.IsOpen || scene.Status != SceneStatus.InProgress)
        {
            return OperationResult.Conflict("Renders can be uploaded only while the scene is in progress.");
        }

        if (await delivery.HasUnclassifiedClientRevisionAsync(sceneId, cancellationToken))
        {
            return OperationResult.Conflict("The manager must classify the client revision request first.");
        }

        var versionNumber = await delivery.GetNextRenderVersionAsync(sceneId, cancellationToken);
        var render = new RenderVersion(sceneId, versionNumber, visualizerId, file.Name, file.Content);

        scene.SubmitRender();
        delivery.AddRender(render);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return OperationResult.Success(render.Id);
    }
}
