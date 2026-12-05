using ArchViz.Domain.Estimation;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

/// <summary>
/// Data access for scenes and their planning records. Add methods only stage entities;
/// <see cref="Common.IUnitOfWork"/> saves them. Rules and locking order live in the handlers.
/// </summary>
public interface ISceneRepository : ISceneQueries
{
    void Add(Scene scene);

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

    void AddRequirementsRevision(SceneRequirementsRevision revision);

    void AddAssessment(SceneAssessment assessment);

    void AddPlanApproval(ScenePlanApproval approval);
}
