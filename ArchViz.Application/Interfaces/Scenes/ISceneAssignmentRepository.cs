using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

public interface ISceneAssignmentRepository
{
    Task<bool> IsActiveVisualizerAsync(
        int sceneId, string visualizerId, CancellationToken cancellationToken);

    /// <summary>True when the user is the active visualizer of any scene of the order.</summary>
    Task<bool> IsActiveVisualizerInOrderAsync(
        int orderId, string visualizerId, CancellationToken cancellationToken);

    /// <summary>Returns the tracked active assignment so that ending it is saved.</summary>
    Task<SceneAssignment?> GetActiveAsync(int sceneId, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> GetActiveVisualizerIdsAsync(
        int sceneId, CancellationToken cancellationToken);

    /// <summary>Stages a new assignment; <see cref="Common.IUnitOfWork"/> saves it.</summary>
    void Add(SceneAssignment assignment);
}
