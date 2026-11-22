namespace ArchViz.Application.Common;

public sealed record AuditEntryResponse(
    long Id, string EntityType, string EntityId, string Action,
    string Changes, string? UserId, DateTimeOffset OccurredAt);

/// <summary>Read side of the audit trail; entries are written automatically on save.</summary>
public interface IAuditLog
{
    Task<PagedResponse<AuditEntryResponse>> ListAsync(
        string? entityType, string? entityId, PageRequest page, CancellationToken cancellationToken);
}
