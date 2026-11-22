using ArchViz.Application.Scenes;
using ArchViz.Domain.Estimation;
using ArchViz.Domain.Scenes;
using Microsoft.EntityFrameworkCore;

namespace ArchViz.Infrastructure.Persistence;

public sealed class SceneRepository(ArchVizDbContext db) : ISceneRepository
{
    public void Add(Scene scene) => db.Scenes.Add(scene);

    public async Task<IReadOnlyList<Scene>> GetByOrderIdAsync(int orderId, CancellationToken cancellationToken)
    {
        return await db.Scenes
            .AsNoTracking()
            .Where(scene => scene.OrderId == orderId)
            .OrderBy(scene => scene.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Scene?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return db.Scenes
            .AsNoTracking()
            .FirstOrDefaultAsync(scene => scene.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Scene>> GetAssignedToAsync(
        string visualizerId, CancellationToken cancellationToken)
    {
        return await db.Scenes
            .AsNoTracking()
            .Where(scene => db.SceneAssignments.Any(assignment =>
                assignment.SceneId == scene.Id &&
                assignment.VisualizerId == visualizerId &&
                assignment.EndedAt == null))
            .OrderBy(scene => scene.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<SceneRequirementsRevision?> GetLatestRequirementsAsync(
        int sceneId, CancellationToken cancellationToken)
    {
        return db.SceneRequirementsRevisions
            .AsNoTracking()
            .Where(revision => revision.SceneId == sceneId)
            .OrderByDescending(revision => revision.VersionNumber)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<SceneRequirementsRevision?> GetLatestAssignedRequirementsAsync(
        int sceneId, string visualizerId, CancellationToken cancellationToken)
    {
        return db.SceneRequirementsRevisions
            .AsNoTracking()
            .Where(revision =>
                revision.SceneId == sceneId &&
                db.SceneAssignments.Any(assignment =>
                    assignment.SceneId == revision.SceneId &&
                    assignment.VisualizerId == visualizerId &&
                    assignment.EndedAt == null))
            .OrderByDescending(revision => revision.VersionNumber)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<SceneAssessment?> GetLatestAssessmentAsync(
        int requirementsRevisionId, CancellationToken cancellationToken)
    {
        return db.Set<SceneAssessment>()
            .AsNoTracking()
            .Where(assessment => assessment.RequirementsRevisionId == requirementsRevisionId)
            .OrderByDescending(assessment => assessment.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Scene?> GetForUpdateAsync(int orderId, int sceneId, CancellationToken cancellationToken)
    {
        var rows = await db.Scenes
            .FromSqlInterpolated($"""SELECT * FROM "Scenes" WHERE "Id" = {sceneId} AND "OrderId" = {orderId} FOR UPDATE""")
            .ToListAsync(cancellationToken);

        return rows.SingleOrDefault();
    }

    public Task<int?> GetOrderIdAsync(int sceneId, CancellationToken cancellationToken)
    {
        return db.Scenes
            .Where(scene => scene.Id == sceneId)
            .Select(scene => (int?)scene.OrderId)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<int> GetNextRequirementsVersionAsync(int sceneId, CancellationToken cancellationToken)
    {
        var last = await db.SceneRequirementsRevisions
            .Where(revision => revision.SceneId == sceneId)
            .MaxAsync(revision => (int?)revision.VersionNumber, cancellationToken);

        return (last ?? 0) + 1;
    }

    public void AddRequirementsRevision(SceneRequirementsRevision revision) =>
        db.SceneRequirementsRevisions.Add(revision);

    public void AddAssessment(SceneAssessment assessment) => db.Set<SceneAssessment>().Add(assessment);

    public void AddPlanApproval(ScenePlanApproval approval) => db.ScenePlanApprovals.Add(approval);
}
