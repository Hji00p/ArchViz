using ArchViz.Application.Orders;

namespace ArchViz.Application.Scenes;

public sealed class GetSceneAssessmentHandler(
    IOrderRepository orders,
    ISceneQueries scenes,
    ISceneHoursPredictor predictor)
{
    public async Task<SceneAssessmentResponse?> HandleAsync(
        int orderId,
        int sceneId,
        string managerId,
        CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken);

        if (order is null || order.ManagerId != managerId)
        {
            return null;
        }

        var scene = await scenes.GetByIdAsync(sceneId, cancellationToken);

        if (scene is null || scene.OrderId != orderId)
        {
            return null;
        }

        var revision = await scenes.GetLatestRequirementsAsync(
            sceneId, cancellationToken);

        if (revision is null)
        {
            return null;
        }

        var assessment = await scenes.GetLatestAssessmentAsync(
            revision.Id, cancellationToken);

        if (assessment is null)
        {
            return null;
        }

        var predictedHours = predictor.PredictHours(assessment);

        return new SceneAssessmentResponse(
            assessment.Id,
            scene.Id,
            revision.Id,
            revision.VersionNumber,
            assessment.ViewsCount,
            assessment.ModelingComplexity,
            assessment.CustomModelingRatio,
            assessment.MaterialsComplexity,
            assessment.LightingComplexity,
            assessment.PostProcessingComplexity,
            predictedHours);
    }
}