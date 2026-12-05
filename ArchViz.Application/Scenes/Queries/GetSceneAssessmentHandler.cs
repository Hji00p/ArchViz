using ArchViz.Application.Estimation;
using ArchViz.Application.Orders;

namespace ArchViz.Application.Scenes;

/// <summary>Latest assessment of the current requirements with its saved prediction, if any.</summary>
public sealed class GetSceneAssessmentHandler(
    IOrderRepository orders,
    ISceneQueries scenes,
    IEstimationRepository estimation)
{
    public async Task<SceneAssessmentResponse?> HandleAsync(
        int orderId, int sceneId, string managerId, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken);
        var scene = await scenes.GetByIdAsync(sceneId, cancellationToken);

        if (order is null || !order.IsManagedBy(managerId) || scene is null || scene.OrderId != orderId)
        {
            return null;
        }

        var revision = await scenes.GetLatestRequirementsAsync(sceneId, cancellationToken);
        var assessment = revision is null
            ? null
            : await scenes.GetLatestAssessmentAsync(revision.Id, cancellationToken);

        if (revision is null || assessment is null)
        {
            return null;
        }

        var prediction = await estimation.GetLatestPredictionAsync(assessment.Id, cancellationToken);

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
            prediction);
    }
}
