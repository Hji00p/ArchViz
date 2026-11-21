using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

public interface ISceneQueries
{
    Task<IReadOnlyList<Scene>> GetByOrderIdAsync(
    int orderId,
    CancellationToken cancellationToken);

    Task<Scene?> GetByIdAsync(
    int id,
    CancellationToken cancellationToken);

    Task<IReadOnlyList<Scene>> GetAssignedToAsync(
    string visualizerId,
    CancellationToken cancellationToken);

    Task<SceneRequirementsRevision?> GetLatestRequirementsAsync(
        int sceneId,
        CancellationToken cancellationToken);

    Task<SceneRequirementsRevision?> GetLatestAssignedRequirementsAsync(
    int sceneId,
    string visualizerId,
    CancellationToken cancellationToken);

    Task<SceneAssessment?> GetLatestAssessmentAsync(
    int requirementsRevisionId,
    CancellationToken cancellationToken);
}
