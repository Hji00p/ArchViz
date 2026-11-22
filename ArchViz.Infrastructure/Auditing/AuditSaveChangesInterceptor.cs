using System.Security.Claims;
using System.Text.Json;
using ArchViz.Domain.Audit;
using ArchViz.Infrastructure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ArchViz.Infrastructure.Auditing;

/// <summary>
/// Writes an <see cref="AuditEntry"/> for every added, changed, or deleted business entity
/// during SaveChanges, inside the same transaction. Identity tables, refresh tokens,
/// and file bytes are skipped: they hold secrets or large data.
/// Bulk ExecuteUpdate calls (order claim, read marks) bypass the change tracker
/// and are not audited.
/// </summary>
public sealed class AuditSaveChangesInterceptor(IHttpContextAccessor httpContext) : SaveChangesInterceptor
{
    private static readonly HashSet<string> SkippedProperties = ["Content", "ConcurrencyStamp"];

    private readonly List<(EntityEntry Entry, string Action, Dictionary<string, object?[]> Changes)> _pending = [];
    private bool _writing;

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (!_writing && eventData.Context is not null)
        {
            Collect(eventData.Context);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        if (!_writing && _pending.Count > 0 && eventData.Context is { } context)
        {
            var userId = httpContext.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var now = DateTimeOffset.UtcNow;

            // Keys of added rows are known only now, after the INSERT.
            foreach (var (entry, action, changes) in _pending)
            {
                var key = string.Join(",", entry.Metadata.FindPrimaryKey()!.Properties
                    .Select(property => entry.Property(property.Name).CurrentValue));

                context.Add(new AuditEntry(
                    entry.Metadata.ClrType.Name, key, action,
                    JsonSerializer.Serialize(changes.ToDictionary(
                        change => change.Key,
                        change => new { old = change.Value[0], @new = change.Value[1] })),
                    userId, now));
            }

            _pending.Clear();
            _writing = true;
            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            finally
            {
                _writing = false;
            }
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        _pending.Clear();
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void Collect(DbContext context)
    {
        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted) ||
                !IsAudited(entry.Metadata.ClrType))
            {
                continue;
            }

            var changes = new Dictionary<string, object?[]>();
            foreach (var property in entry.Properties)
            {
                if (SkippedProperties.Contains(property.Metadata.Name) ||
                    (entry.State == EntityState.Modified && !property.IsModified))
                {
                    continue;
                }

                var oldValue = entry.State == EntityState.Added ? null : property.OriginalValue;
                var newValue = entry.State == EntityState.Deleted ? null : property.CurrentValue;
                changes[property.Metadata.Name] = [oldValue, newValue];
            }

            if (changes.Count > 0)
            {
                _pending.Add((entry, entry.State.ToString(), changes));
            }
        }
    }

    private static bool IsAudited(Type type) =>
        type.Namespace?.StartsWith("ArchViz.Domain", StringComparison.Ordinal) == true &&
        type != typeof(AuditEntry) &&
        type != typeof(Domain.Communication.Notification);
}
