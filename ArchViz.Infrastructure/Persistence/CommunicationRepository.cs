using ArchViz.Application.Communication;
using ArchViz.Domain.Communication;
using Microsoft.EntityFrameworkCore;

namespace ArchViz.Infrastructure.Persistence;

public sealed class CommunicationRepository(ArchVizDbContext db) : ICommunicationRepository
{
    public async Task<IReadOnlyList<ChatMessageResponse>> ListMessagesAsync(
        int orderId, int? sceneId, int? beforeId, int take, CancellationToken cancellationToken)
    {
        // Order chat messages store OrderId; scene chat messages store only SceneId.
        var chat = sceneId is null
            ? db.ChatMessages.Where(message => message.OrderId == orderId)
            : db.ChatMessages.Where(message => message.SceneId == sceneId);

        return await chat
            .Where(message => beforeId == null || message.Id < beforeId)
            .OrderByDescending(message => message.Id)
            .Take(take)
            .Select(message => new ChatMessageResponse(
                message.Id, message.SenderId, message.Content, message.SentAt))
            .ToListAsync(cancellationToken);
    }

    public void AddMessage(ChatMessage message) => db.ChatMessages.Add(message);

    public void AddNotifications(IEnumerable<Notification> notifications) =>
        db.Notifications.AddRange(notifications);

    public async Task<IReadOnlyList<NotificationResponse>> ListNotificationsAsync(
        string userId, int? beforeId, int take, CancellationToken cancellationToken)
    {
        return await db.Notifications
            .Where(item => item.UserId == userId && (beforeId == null || item.Id < beforeId))
            .OrderByDescending(item => item.Id)
            .Take(take)
            .Select(item => new NotificationResponse(
                item.Id, item.Title, item.OrderId, item.SceneId, item.CreatedAt, item.ReadAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> MarkReadAsync(
        int notificationId, string userId, DateTimeOffset readAt, CancellationToken cancellationToken)
    {
        var updated = await db.Notifications
            .Where(item => item.Id == notificationId && item.UserId == userId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(item => item.ReadAt, item => item.ReadAt ?? readAt),
                cancellationToken);

        return updated == 1;
    }
}
