namespace ArchViz.Domain.Audit;

/// <summary>
/// One saved change of a business entity: who changed what and when.
/// Written automatically on every SaveChanges, so handlers do not create it themselves.
/// </summary>
public sealed class AuditEntry
{
    public long Id { get; private set; }
    public string EntityType { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;

    /// <summary>Added, Modified, or Deleted.</summary>
    public string Action { get; private set; } = string.Empty;

    /// <summary>JSON object: property name → { old, new }.</summary>
    public string Changes { get; private set; } = "{}";

    /// <summary>Null when the change did not come from an authenticated request.</summary>
    public string? UserId { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    private AuditEntry() { }

    public AuditEntry(
        string entityType, string entityId, string action, string changes,
        string? userId, DateTimeOffset occurredAt)
    {
        EntityType = entityType;
        EntityId = entityId;
        Action = action;
        Changes = changes;
        UserId = userId;
        OccurredAt = occurredAt;
    }
}
