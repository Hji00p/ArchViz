using ArchViz.Application.Common;
using ArchViz.Application.Communication;
using ArchViz.Application.Orders;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

/// <summary>
/// Adds a new immutable version of the scene requirements. The visualizer always
/// assesses the latest version.
/// </summary>
public sealed class AddSceneRequirementsHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    ISceneAssignmentRepository assignments,
    Notifier notifier,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult<RequirementsCreatedResponse>> HandleAsync(
        int orderId, int sceneId, string requirements, string managerId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var order = await orders.GetForUpdateAsync(orderId, cancellationToken);
        if (order is null || !order.IsManagedBy(managerId))
        {
            return OperationResult<RequirementsCreatedResponse>.NotFound();
        }

        var scene = await scenes.GetForUpdateAsync(orderId, sceneId, cancellationToken);
        if (scene is null)
        {
            return OperationResult<RequirementsCreatedResponse>.NotFound();
        }

        if (!order.IsActive || scene.Status != SceneStatus.AwaitingAssessment)
        {
            return OperationResult<RequirementsCreatedResponse>.Conflict(
                "Requirements can be changed only while the scene awaits assessment.");
        }

        var versionNumber = await scenes.GetNextRequirementsVersionAsync(sceneId, cancellationToken);
        var revision = new SceneRequirementsRevision(sceneId, versionNumber, requirements, managerId);
        scenes.AddRequirementsRevision(revision);

        notifier.Notify(
            await assignments.GetActiveVisualizerIdsAsync(sceneId, cancellationToken),
            $"Requirements of scene \"{scene.Name}\" were updated (v{versionNumber})",
            orderId, sceneId);
        notifier.Stage();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifier.PublishAsync(cancellationToken);

        return OperationResult<RequirementsCreatedResponse>.Success(
            new RequirementsCreatedResponse(revision.Id, versionNumber));
    }
}
