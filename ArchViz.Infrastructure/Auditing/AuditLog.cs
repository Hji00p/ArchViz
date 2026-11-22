using ArchViz.Application.Common;
using ArchViz.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ArchViz.Infrastructure.Auditing;

public sealed class AuditLog(ArchVizDbContext db) : IAuditLog
{
    public async Task<PagedResponse<AuditEntryResponse>> ListAsync(
        string? entityType, string? entityId, PageRequest page, CancellationToken cancellationToken)
    {
        var query = db.AuditEntries.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(entityType))
        {
            query = query.Where(entry => entry.EntityType == entityType);
        }

        if (!string.IsNullOrWhiteSpace(entityId))
        {
            query = query.Where(entry => entry.EntityId == entityId);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(entry => entry.Id)
            .Skip(page.Skip)
            .Take(page.Size)
            .Select(entry => new AuditEntryResponse(
                entry.Id, entry.EntityType, entry.EntityId, entry.Action,
                entry.Changes, entry.UserId, entry.OccurredAt))
            .ToListAsync(cancellationToken);

        return new PagedResponse<AuditEntryResponse>(items, page.Page, page.Size, total);
    }
}
