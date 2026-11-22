using ArchViz.Application.Scenes;
using ArchViz.Domain.Scenes;
using Microsoft.EntityFrameworkCore;

namespace ArchViz.Infrastructure.Persistence;

public sealed class SceneAssignmentRepository(ArchVizDbContext db) : ISceneAssignmentRepository
{
    public Task<bool> IsActiveVisualizerAsync(
        int sceneId, string visualizerId, CancellationToken cancellationToken)
    {
        return Active(sceneId).AnyAsync(
            assignment => assignment.VisualizerId == visualizerId, cancellationToken);
    }

    public Task<bool> IsActiveVisualizerInOrderAsync(
        int orderId, string visualizerId, CancellationToken cancellationToken)
    {
        return db.SceneAssignments.AnyAsync(
            assignment => assignment.VisualizerId == visualizerId &&
                          assignment.EndedAt == null &&
                          db.Scenes.Any(scene => scene.Id == assignment.SceneId && scene.OrderId == orderId),
            cancellationToken);
    }

    public Task<SceneAssignment?> GetActiveAsync(int sceneId, CancellationToken cancellationToken)
    {
        return Active(sceneId).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetActiveVisualizerIdsAsync(
        int sceneId, CancellationToken cancellationToken)
    {
        return await Active(sceneId)
            .Select(assignment => assignment.VisualizerId)
            .ToListAsync(cancellationToken);
    }

    public void Add(SceneAssignment assignment) => db.SceneAssignments.Add(assignment);

    private IQueryable<SceneAssignment> Active(int sceneId) =>
        db.SceneAssignments.Where(assignment =>
            assignment.SceneId == sceneId && assignment.EndedAt == null);
}
