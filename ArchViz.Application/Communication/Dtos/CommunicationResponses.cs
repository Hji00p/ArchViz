namespace ArchViz.Application.Communication;

public sealed record ChatMessageResponse(int Id, string SenderId, string Content, DateTimeOffset SentAt);

public sealed record NotificationResponse(
    int Id, string Title, int OrderId, int? SceneId,
    DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);
