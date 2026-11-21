namespace ArchViz.Application.Scenes;

public sealed record TimeEntryResponse(
    int Id, string UserId, DateOnly WorkDate, decimal Hours, string Description);

public sealed record SceneTimeSummary(
    decimal? ApprovedHours, decimal ActualHours, bool IsOverPlan,
    IReadOnlyList<TimeEntryResponse> Entries);
