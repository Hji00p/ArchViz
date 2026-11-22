using ArchViz.Application.Common;

namespace ArchViz.Application.Users;

public sealed class GetAuditLogHandler(IAuditLog auditLog)
{
    public Task<PagedResponse<AuditEntryResponse>> HandleAsync(
        string? entityType, string? entityId, PageRequest page, CancellationToken cancellationToken) =>
        auditLog.ListAsync(entityType, entityId, page, cancellationToken);
}
