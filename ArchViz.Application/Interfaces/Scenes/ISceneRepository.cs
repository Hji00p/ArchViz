using ArchViz.Domain.Estimation;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

public interface ISceneRepository : ISceneQueries
{
    Task<int?> AddAsync(
        Scene scene,
        string managerId,
        CancellationToken cancellationToken);

    Task<int?> AddAssignmentAsync(
    SceneAssignment assignment,
    string managerId,
    CancellationToken cancellationToken);

    Task<bool> HasActiveAssignmentAsync(
        int sceneId,
        CancellationToken cancellationToken);

    Task<int?> AddRequirementsRevisionAsync(
    SceneRequirementsRevision revision,
    CancellationToken cancellationToken);

    Task<int?> TrySubmitAssessmentAsync(
    Scene scene,
    SceneAssessment assessment,
    CancellationToken cancellationToken);

    Task<int?> TryApprovePlanAsync(
    Scene scene,
    ScenePlanApproval approval,
    CancellationToken cancellationToken);

    Task<bool> TryStartWorkAsync(
    Scene scene,
    string visualizerId,
    CancellationToken cancellationToken);

    Task<Scene?> GetAssignedSceneAsync(
    int sceneId,
    string visualizerId,
    CancellationToken cancellationToken);

    /// <summary>Loads a tracked scene of the order and locks its row. Lock the order first.</summary>
    Task<Scene?> GetForUpdateAsync(
        int orderId,
        int sceneId,
        CancellationToken cancellationToken);

    Task<int?> GetOrderIdAsync(
        int sceneId,
        CancellationToken cancellationToken);

    Task<int> GetNextRequirementsVersionAsync(
        int sceneId,
        CancellationToken cancellationToken);

    /// <summary>Stages a revision inside the current unit of work, without its own transaction.</summary>
    void AddRequirementsRevision(SceneRequirementsRevision revision);
}