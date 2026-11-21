using ArchViz.Domain.Communication;

namespace ArchViz.Application.Communication;

public interface ICommunicationRepository
{
    /// <summary>Order chat when sceneId is null, otherwise the internal scene chat.</summary>
    Task<IReadOnlyList<ChatMessageResponse>> ListMessagesAsync(
        int orderId, int? sceneId, int? beforeId, int take, CancellationToken cancellationToken);

    void AddMessage(ChatMessage message);

    void AddNotifications(IEnumerable<Notification> notifications);

    Task<IReadOnlyList<NotificationResponse>> ListNotificationsAsync(
        string userId, int? beforeId, int take, CancellationToken cancellationToken);

    /// <summary>Returns false when the notification does not exist or belongs to someone else.</summary>
    Task<bool> MarkReadAsync(
        int notificationId, string userId, DateTimeOffset readAt, CancellationToken cancellationToken);
}
