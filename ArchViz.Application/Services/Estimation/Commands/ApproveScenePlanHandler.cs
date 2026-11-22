using ArchViz.Application.Common;
using ArchViz.Application.Communication;
using ArchViz.Application.Orders;
using ArchViz.Application.Scenes;
using ArchViz.Domain.Estimation;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Estimation;

/// <summary>
/// The manager fixes the planned hours of a scene: AwaitingPlanApproval → Ready.
/// Hours that differ from the prediction need a reason.
/// </summary>
public sealed class ApproveScenePlanHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    ISceneAssignmentRepository assignments,
    IEstimationRepository estimation,
    Notifier notifier,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, int sceneId, string managerId,
        int predictionId, decimal approvedHours, string? adjustmentReason,
        CancellationToken cancellationToken)
    {
        if (approvedHours <= 0)
        {
            return OperationResult.Invalid("Approved hours must be greater than zero.");
        }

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

        if (!order.IsActive || scene.Status != SceneStatus.AwaitingPlanApproval)
        {
            return OperationResult.Conflict("The scene is not awaiting plan approval.");
        }

        // The prediction must belong to the latest assessment of the latest requirements,
        // so an approval cannot be based on an outdated estimate.
        var revision = await scenes.GetLatestRequirementsAsync(sceneId, cancellationToken);
        var assessment = revision is null
            ? null
            : await scenes.GetLatestAssessmentAsync(revision.Id, cancellationToken);
        var prediction = await estimation.GetPredictionByIdAsync(predictionId, cancellationToken);

        if (assessment is null || prediction is null || prediction.AssessmentId != assessment.Id)
        {
            return OperationResult.Conflict(
                "The prediction does not belong to the latest assessment. Save a new prediction first.");
        }

        if (approvedHours != prediction.PredictedHours && string.IsNullOrWhiteSpace(adjustmentReason))
        {
            return OperationResult.Invalid(
                "An adjustment reason is required when approved hours differ from the prediction.");
        }

        var approval = new ScenePlanApproval(prediction.Id, managerId, approvedHours, adjustmentReason);
        scene.ApprovePlan();
        scenes.AddPlanApproval(approval);

        notifier.Notify(
            await assignments.GetActiveVisualizerIdsAsync(sceneId, cancellationToken),
            $"Plan of scene \"{scene.Name}\" was approved: {approvedHours} h. You can start.",
            orderId, sceneId);
        notifier.Stage();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifier.PublishAsync(cancellationToken);

        return OperationResult.Success(approval.Id);
    }
}
