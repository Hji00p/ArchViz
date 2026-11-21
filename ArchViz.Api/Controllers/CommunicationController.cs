using ArchViz.Application.Communication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchViz.Api.Controllers;

[Authorize]
[Route("api")]
public sealed class CommunicationController : ApiControllerBase
{
    [HttpGet("orders/{orderId:int}/messages")]
    public Task<IActionResult> GetOrderMessages(
        int orderId, int? beforeId, [FromServices] GetChatMessagesHandler handler, CancellationToken ct) =>
        ListAsync(handler, orderId, sceneId: null, beforeId, ct);

    [HttpPost("orders/{orderId:int}/messages")]
    public Task<IActionResult> SendOrderMessage(
        int orderId, SendChatMessage request, [FromServices] SendChatMessageHandler handler, CancellationToken ct) =>
        SendAsync(handler, orderId, sceneId: null, request, ct);

    [HttpGet("orders/{orderId:int}/scenes/{sceneId:int}/messages")]
    public Task<IActionResult> GetSceneMessages(
        int orderId, int sceneId, int? beforeId, [FromServices] GetChatMessagesHandler handler,
        CancellationToken ct) =>
        ListAsync(handler, orderId, sceneId, beforeId, ct);

    [HttpPost("orders/{orderId:int}/scenes/{sceneId:int}/messages")]
    public Task<IActionResult> SendSceneMessage(
        int orderId, int sceneId, SendChatMessage request, [FromServices] SendChatMessageHandler handler,
        CancellationToken ct) =>
        SendAsync(handler, orderId, sceneId, request, ct);

    [HttpGet("notifications")]
    public async Task<IActionResult> GetNotifications(
        int? beforeId, [FromServices] GetNotificationsHandler handler, CancellationToken ct) =>
        Ok(await handler.ListAsync(CurrentUserId, beforeId, ct));

    [HttpPut("notifications/{notificationId:int}/read")]
    public async Task<IActionResult> ReadNotification(
        int notificationId, [FromServices] GetNotificationsHandler handler, CancellationToken ct) =>
        await handler.MarkReadAsync(notificationId, CurrentUserId, ct) ? NoContent() : NotFound();

    private async Task<IActionResult> ListAsync(
        GetChatMessagesHandler handler, int orderId, int? sceneId, int? beforeId, CancellationToken ct)
    {
        var messages = await handler.HandleAsync(orderId, sceneId, CurrentUserId, beforeId, ct);
        return messages is null ? NotFound() : Ok(messages);
    }

    private async Task<IActionResult> SendAsync(
        SendChatMessageHandler handler, int orderId, int? sceneId, SendChatMessage request, CancellationToken ct)
    {
        var result = await handler.HandleAsync(orderId, sceneId, CurrentUserId, request.Content, ct);
        return ToActionResult(result, created: true);
    }
}
