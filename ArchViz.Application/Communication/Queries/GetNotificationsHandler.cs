namespace ArchViz.Application.Communication;

public sealed class GetNotificationsHandler(ICommunicationRepository communication)
{
    public const int PageSize = 50;

    public Task<IReadOnlyList<NotificationResponse>> ListAsync(
        string userId, int? beforeId, CancellationToken cancellationToken) =>
        communication.ListNotificationsAsync(userId, beforeId, PageSize, cancellationToken);

    /// <summary>Returns false when the notification is missing or belongs to someone else.</summary>
    public Task<bool> MarkReadAsync(
        int notificationId, string userId, CancellationToken cancellationToken) =>
        communication.MarkReadAsync(notificationId, userId, DateTimeOffset.UtcNow, cancellationToken);
}
