using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

public sealed class SubmitSceneAssessmentHandler(
    ISceneRepository scenes)
{
    public async Task<SubmitSceneAssessmentResult> HandleAsync(
        int sceneId,
        string visualizerId,
        SubmitSceneAssessmentInput input,
        CancellationToken cancellationToken)
    {
        var revision = await scenes.GetLatestAssignedRequirementsAsync(
            sceneId, visualizerId, cancellationToken);

        if (revision is null)
        {
            return new(SubmitSceneAssessmentStatus.NotFound);
        }

        if (revision.Id != input.RequirementsRevisionId)
        {
            return new(SubmitSceneAssessmentStatus.Conflict);
        }

        var scene = await scenes.GetByIdAsync(
            sceneId, cancellationToken);

        if (scene is null)
        {
            return new(SubmitSceneAssessmentStatus.NotFound);
        }

        if (scene.Status != SceneStatus.AwaitingAssessment)
        {
            return new(SubmitSceneAssessmentStatus.Conflict);
        }

        var assessment = new SceneAssessment(
            revision.Id,
            visualizerId,
            input.ViewsCount,
            input.ModelingComplexity,
            input.CustomModelingRatio,
            input.MaterialsComplexity,
            input.LightingComplexity,
            input.PostProcessingComplexity);

        scene.SubmitAssessment();

        var assessmentId = await scenes.TrySubmitAssessmentAsync(
            scene, assessment, cancellationToken);

        return assessmentId is null
            ? new(SubmitSceneAssessmentStatus.Conflict)
            : new(SubmitSceneAssessmentStatus.Success, assessmentId);
    }
}