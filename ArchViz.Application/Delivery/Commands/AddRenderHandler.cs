using ArchViz.Application.Common;
using ArchViz.Application.Communication;
using ArchViz.Application.Orders;
using ArchViz.Application.Scenes;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Delivery;

/// <summary>
/// The active visualizer uploads a new render version: InProgress → InternalReview.
/// Open internal requests and client corrections are marked as fixed by this version.
/// </summary>
public sealed class AddRenderHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    ISceneAssignmentRepository assignments,
    IDeliveryRepository delivery,
    IFileStorage storage,
    Notifier notifier,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, int sceneId, string visualizerId, FileUpload file,
        CancellationToken cancellationToken)
    {
        var error = FilePolicy.Validate(FileKind.Render, file.FileName, file.Length);
        if (error is not null)
        {
            return OperationResult.Invalid(error);
        }

        if (!await DeliveryFiles.LooksLikeImageAsync(file.Content, cancellationToken))
        {
            return OperationResult.Invalid("The file content is not a PNG, JPEG, WebP, TIFF, or EXR image.");
        }

        if (!await assignments.IsActiveVisualizerAsync(sceneId, visualizerId, cancellationToken))
        {
            return OperationResult.NotFound();
        }

        var result = await DeliveryFiles.StoreThenSaveAsync(storage, file, async storageKey =>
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
            var render = new RenderVersion(
                sceneId, versionNumber, visualizerId, file.FileName,
                FilePolicy.TryGetContentType(FileKind.Render, file.FileName)!,
                file.Length, storageKey);

            scene.SubmitRender();
            delivery.AddRender(render);

            // Saved first to get the render ID for the resolved requests.
            await unitOfWork.SaveChangesAsync(cancellationToken);

            foreach (var revision in await delivery.GetRevisionsAwaitingRenderAsync(sceneId, cancellationToken))
            {
                revision.Resolve(render.Id);
            }

            notifier.Notify(order.ManagerId,
                $"New render v{versionNumber} of scene \"{scene.Name}\" waits for review", orderId, sceneId);
            notifier.Stage();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return OperationResult.Success(render.Id);
        }, cancellationToken);

        await notifier.PublishAsync(cancellationToken);
        return result;
    }
}
