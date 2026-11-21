using ArchViz.Application.Scenes;
using ArchViz.Domain.Estimation;

namespace ArchViz.Application.Estimation;

public sealed class SaveScenePredictionHandler(
    GetSceneAssessmentHandler getAssessment,
    IEstimationRepository estimation)
{
    private const string ModelVersion = "synthetic-sdca-v1";

    public async Task<SaveScenePredictionResult> HandleAsync(
        int orderId,
        int sceneId,
        string managerId,
        CancellationToken cancellationToken)
    {
        var assessment = await getAssessment.HandleAsync(
            orderId, sceneId, managerId, cancellationToken);

        if (assessment is null)
        {
            return new(SaveScenePredictionStatus.AssessmentNotFound);
        }

        var model = await estimation.GetModelVersionAsync(
            ModelVersion, cancellationToken);

        if (model is null)
        {
            return new(SaveScenePredictionStatus.ModelNotRegistered);
        }

        var prediction = await estimation.GetPredictionAsync(
            assessment.Id, model.Id, cancellationToken);

        if (prediction is null)
        {
            prediction = await estimation.AddPredictionAsync(
                new MLPrediction(
                    assessment.Id,
                    model.Id,
                    assessment.PredictedHours),
                cancellationToken);
        }

        return new(
            SaveScenePredictionStatus.Success,
            prediction.Id,
            prediction.PredictedHours);
    }
}