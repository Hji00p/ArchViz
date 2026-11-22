using ArchViz.Application.Communication;
using Microsoft.AspNetCore.SignalR;

namespace ArchViz.Api.Realtime;

/// <summary>
/// Sends saved notifications to connected users. Failures are only logged: the notification
/// is already in the database, so the user still sees it on the next list request.
/// </summary>
public sealed class SignalRNotificationPublisher(
    IHubContext<NotificationsHub> hub,
    ILogger<SignalRNotificationPublisher> logger) : INotificationPublisher
{
    public async Task PublishAsync(
        IReadOnlyCollection<(string UserId, NotificationResponse Notification)> notifications,
        CancellationToken cancellationToken)
    {
        foreach (var (userId, notification) in notifications)
        {
            try
            {
                await hub.Clients.User(userId)
                    .SendAsync(NotificationsHub.NotificationEvent, notification, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Could not push notification {NotificationId}.", notification.Id);
            }
        }
    }
}
