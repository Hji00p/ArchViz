namespace ArchViz.Application.Communication;

/// <summary>
/// Pushes saved notifications to connected users in real time (SignalR in the API).
/// Delivery is best effort: notifications are already in the database, so a user who
/// is offline sees them on the next GET /api/notifications.
/// </summary>
public interface INotificationPublisher
{
    Task PublishAsync(
        IReadOnlyCollection<(string UserId, NotificationResponse Notification)> notifications,
        CancellationToken cancellationToken);
}
