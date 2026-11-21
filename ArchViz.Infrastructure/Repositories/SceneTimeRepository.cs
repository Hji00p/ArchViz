using ArchViz.Application.Scenes;
using ArchViz.Domain.Scenes;
using Microsoft.EntityFrameworkCore;

namespace ArchViz.Infrastructure.Persistence;

public sealed class SceneTimeRepository(ArchVizDbContext db) : ISceneTimeRepository
{
    public Task<TimeEntry?> GetOwnEntryAsync(
        int sceneId, int entryId, string userId, CancellationToken cancellationToken)
    {
        return db.TimeEntries.SingleOrDefaultAsync(
            entry => entry.Id == entryId && entry.SceneId == sceneId && entry.UserId == userId,
            cancellationToken);
    }

    public void Add(TimeEntry entry) => db.TimeEntries.Add(entry);

    public void AddChange(TimeEntryChange change) => db.TimeEntryChanges.Add(change);

    public async Task<IReadOnlyList<TimeEntryResponse>> ListAsync(
        int sceneId, string? userId, CancellationToken cancellationToken)
    {
        return await db.TimeEntries
            .Where(entry => entry.SceneId == sceneId && (userId == null || entry.UserId == userId))
            .OrderByDescending(entry => entry.WorkDate)
            .ThenByDescending(entry => entry.Id)
            .Select(entry => new TimeEntryResponse(
                entry.Id, entry.UserId, entry.WorkDate, entry.Hours, entry.Description))
            .ToListAsync(cancellationToken);
    }

    public Task<decimal?> GetApprovedHoursAsync(int sceneId, CancellationToken cancellationToken)
    {
        return (
            from approval in db.ScenePlanApprovals
            join prediction in db.MLPredictions on approval.PredictionId equals prediction.Id
            join assessment in db.Set<SceneAssessment>()
                on prediction.AssessmentId equals assessment.Id
            join revision in db.SceneRequirementsRevisions
                on assessment.RequirementsRevisionId equals revision.Id
            where revision.SceneId == sceneId
            orderby approval.ApprovedAt descending, approval.Id descending
            select (decimal?)approval.ApprovedHours
        ).FirstOrDefaultAsync(cancellationToken);
    }
}
