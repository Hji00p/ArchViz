using ArchViz.Application.Orders;
using ArchViz.Application.Scenes;
using ArchViz.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchViz.Api.Controllers;

[Authorize]
[Route("api/orders")]
public sealed class OrderWorkflowController : ApiControllerBase
{
    [Authorize(Roles = Roles.Manager)]
    [HttpPost("{orderId:int}/transfer-requests")]
    public async Task<IActionResult> Transfer(
        int orderId, RequestOrderTransfer request,
        [FromServices] RequestOrderTransferHandler handler, CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            orderId, CurrentUserId, request.TargetManagerId, request.Reason, ct);
        return ToActionResult(result, created: true);
    }

    [Authorize(Roles = Roles.Client)]
    [HttpPost("{orderId:int}/cancellation-requests")]
    public async Task<IActionResult> Cancel(
        int orderId, RequestOrderCancellation request,
        [FromServices] RequestOrderCancellationHandler handler, CancellationToken ct)
    {
        var result = await handler.HandleAsync(orderId, CurrentUserId, request.Reason, ct);
        return ToActionResult(result, created: true);
    }

    [HttpGet("workflow-requests")]
    public async Task<IActionResult> ListRequests(
        [FromServices] GetOrderRequestsHandler handler, CancellationToken ct)
    {
        return Ok(await handler.HandleAsync(CurrentUserId, ct));
    }

    [Authorize(Roles = Roles.Manager)]
    [HttpPost("workflow-requests/{requestId:int}/decision")]
    public async Task<IActionResult> Decide(
        int requestId, DecideOrderRequest request,
        [FromServices] DecideOrderRequestHandler handler, CancellationToken ct)
    {
        var result = await handler.HandleAsync(requestId, CurrentUserId, request.Accept!.Value, ct);
        return ToActionResult(result);
    }

    [Authorize(Roles = Roles.Manager)]
    [HttpPost("{orderId:int}/scenes/{sceneId:int}/reassign")]
    public async Task<IActionResult> Reassign(
        int orderId, int sceneId, ReassignScene request,
        [FromServices] ReassignVisualizerHandler handler, CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            orderId, sceneId, CurrentUserId, request.VisualizerId, request.Reason, ct);
        return ToActionResult(result, created: true);
    }
}
