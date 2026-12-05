using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

public interface ISceneTimeRepository
{
    /// <summary>Returns the tracked entry of this user so that edits are saved.</summary>
    Task<TimeEntry?> GetOwnEntryAsync(
        int sceneId, int entryId, string userId, CancellationToken cancellationToken);

    void Add(TimeEntry entry);

    void AddChange(TimeEntryChange change);

    /// <summary>Lists entries of the scene, or only one user's entries when userId is set.</summary>
    Task<IReadOnlyList<TimeEntryResponse>> ListAsync(
        int sceneId, string? userId, CancellationToken cancellationToken);

    /// <summary>Hours of the latest plan approval for any requirements version of the scene.</summary>
    Task<decimal?> GetApprovedHoursAsync(int sceneId, CancellationToken cancellationToken);
}
