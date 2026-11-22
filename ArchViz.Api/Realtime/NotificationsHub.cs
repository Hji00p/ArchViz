using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ArchViz.Api.Realtime;

/// <summary>
/// Real-time channel for notifications. The client connects to /hubs/notifications with
/// ?access_token=JWT and listens for the "notification" event. SignalR maps each connection
/// to the user ID from the token, so the server can send to one user on all their devices.
/// The hub has no methods to call: clients only receive.
/// </summary>
[Authorize]
public sealed class NotificationsHub : Hub
{
    public const string Path = "/hubs/notifications";
    public const string NotificationEvent = "notification";
}
