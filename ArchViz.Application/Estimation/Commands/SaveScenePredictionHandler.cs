using ArchViz.Application.Common;
using ArchViz.Application.Orders;
using ArchViz.Application.Scenes;
using ArchViz.Domain.Estimation;

namespace ArchViz.Application.Estimation;

/// <summary>
/// Runs the active ML model for the latest assessment and saves the result.
/// Calling it again returns the same prediction for the same assessment and model version.
/// The prediction means the total person-hours of the scene for its current requirements.
/// </summary>
public sealed class SaveScenePredictionHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    IEstimationRepository estimation,
    ISceneHoursPredictor predictor,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult<SavedPredictionResponse>> HandleAsync(
        int orderId, int sceneId, string managerId, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        // The order lock makes concurrent calls wait, so only one prediction is created.
        var order = await orders.GetForUpdateAsync(orderId, cancellationToken);
        var scene = await scenes.GetByIdAsync(sceneId, cancellationToken);
        if (order is null || !order.IsManagedBy(managerId) || scene is null || scene.OrderId != orderId)
        {
            return OperationResult<SavedPredictionResponse>.NotFound();
        }

        var revision = await scenes.GetLatestRequirementsAsync(sceneId, cancellationToken);
        var assessment = revision is null
            ? null
            : await scenes.GetLatestAssessmentAsync(revision.Id, cancellationToken);
        if (assessment is null)
        {
            return OperationResult<SavedPredictionResponse>.NotFound();
        }

        var model = await estimation.GetActiveModelVersionAsync(cancellationToken);
        if (model is null)
        {
            return OperationResult<SavedPredictionResponse>.Conflict(
                "No ML model version is active. An administrator must activate one.");
        }

        var prediction = await estimation.GetPredictionAsync(assessment.Id, model.Id, cancellationToken);
        if (prediction is null)
        {
            var hours = predictor.PredictHours(assessment, model.ModelPath);
            prediction = new MLPrediction(assessment.Id, model.Id, Math.Max(hours, 0.5m));
            estimation.AddPrediction(prediction);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return OperationResult<SavedPredictionResponse>.Success(new SavedPredictionResponse(
            prediction.Id, prediction.PredictedHours, model.Version, prediction.CreatedAt));
    }
}
