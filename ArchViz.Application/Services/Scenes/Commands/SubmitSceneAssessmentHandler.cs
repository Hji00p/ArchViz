using ArchViz.Application.Common;
using ArchViz.Application.Communication;
using ArchViz.Application.Orders;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

/// <summary>
/// The active visualizer rates the complexity of the latest requirements.
/// The assessment and the move to AwaitingPlanApproval are saved together.
/// </summary>
public sealed class SubmitSceneAssessmentHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    ISceneAssignmentRepository assignments,
    Notifier notifier,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int sceneId, string visualizerId, SubmitSceneAssessmentRequest input,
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

        if (!order.IsActive || scene.Status != SceneStatus.AwaitingAssessment)
        {
            return OperationResult.Conflict("The scene is not waiting for an assessment.");
        }

        var latest = await scenes.GetLatestRequirementsAsync(sceneId, cancellationToken);
        if (latest is null)
        {
            return OperationResult.Conflict("The scene has no requirements yet.");
        }

        if (latest.Id != input.RequirementsRevisionId)
        {
            return OperationResult.Conflict(
                $"The requirements changed. Assess the latest version v{latest.VersionNumber} (ID {latest.Id}).");
        }

        var assessment = new SceneAssessment(
            latest.Id,
            visualizerId,
            input.ViewsCount,
            input.ModelingComplexity,
            input.CustomModelingRatio!.Value,
            input.MaterialsComplexity,
            input.LightingComplexity,
            input.PostProcessingComplexity);

        scene.SubmitAssessment();
        scenes.AddAssessment(assessment);
        notifier.Notify(order.ManagerId, $"Scene \"{scene.Name}\" was assessed", order.Id, sceneId);
        notifier.Stage();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifier.PublishAsync(cancellationToken);

        return OperationResult.Success(assessment.Id);
    }
}
