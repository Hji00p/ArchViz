namespace ArchViz.Application.Orders;

public sealed record OrderActionResponse(
    int Id, int OrderId, string Kind, string Status, string RequestedById,
    string? TargetManagerId, string Reason, DateTimeOffset RequestedAt,
    DateTimeOffset? DecidedAt);
