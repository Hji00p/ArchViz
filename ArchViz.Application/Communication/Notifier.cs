using ArchViz.Application.Common;
using ArchViz.Domain.Communication;

namespace ArchViz.Application.Communication;

/// <summary>
/// Creates notifications about business events. A handler calls <see cref="Notify"/> inside its
/// transaction and finishes with <see cref="CommitAsync"/>: the notifications are saved together with
/// the change, and online users hear about it only after the commit, never about a rolled-back change.
/// </summary>
public sealed class Notifier(ICommunicationRepository communication, INotificationPublisher publisher)
{
    private readonly List<Notification> _pending = [];
    private readonly List<Notification> _staged = [];

    public void Notify(string? userId, string title, int orderId, int? sceneId = null)
    {
        if (!string.IsNullOrWhiteSpace(userId))
        {
            _pending.Add(new Notification(userId, title, orderId, sceneId));
        }
    }

    public void Notify(IEnumerable<string> userIds, string title, int orderId, int? sceneId = null)
    {
        foreach (var userId in userIds.Distinct())
        {
            Notify(userId, title, orderId, sceneId);
        }
    }

    /// <summary>
    /// The usual end of a use case: saves the change with its notifications, commits, then publishes.
    /// </summary>
    public async Task CommitAsync(
        IUnitOfWork unitOfWork, IUnitOfWorkTransaction transaction, CancellationToken cancellationToken)
    {
        Stage();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await PublishAsync(cancellationToken);
    }

    /// <summary>Adds pending notifications to the unit of work. Call before SaveChanges.</summary>
    public void Stage()
    {
        communication.AddNotifications(_pending);
        _staged.AddRange(_pending);
        _pending.Clear();
    }

    /// <summary>Sends the saved notifications to online users. Call after the commit.</summary>
    public async Task PublishAsync(CancellationToken cancellationToken)
    {
        if (_staged.Count == 0)
        {
            return;
        }

        var messages = _staged
            .Select(item => (item.UserId, new NotificationResponse(
                item.Id, item.Title, item.OrderId, item.SceneId, item.CreatedAt, item.ReadAt)))
            .ToArray();

        _staged.Clear();
        await publisher.PublishAsync(messages, cancellationToken);
    }
}
