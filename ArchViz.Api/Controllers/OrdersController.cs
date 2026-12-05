using ArchViz.Application.Common;
using ArchViz.Application.Orders;
using ArchViz.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchViz.Api.Controllers;

[Authorize]
[Route("api/orders")]
public sealed class OrdersController(GetOrdersHandler getOrders) : ApiControllerBase
{
    [Authorize(Roles = Roles.Client)]
    [HttpPost]
    public async Task<IActionResult> Submit(
        SubmitOrderRequest request, [FromServices] SubmitOrderHandler handler, CancellationToken ct)
    {
        var result = await handler.HandleAsync(request.Title, request.Description, CurrentUserId, ct);
        return result.Status == OperationStatus.Success
            ? CreatedAtAction(nameof(GetById), new { id = result.Id }, new { id = result.Id })
            : ToActionResult(result);
    }

    [Authorize(Roles = Roles.Client)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct) =>
        OkOrNotFound(await getOrders.GetForClientAsync(id, CurrentUserId, ct));

    /// <summary>The client's own orders, newest first.</summary>
    [Authorize(Roles = Roles.Client)]
    [HttpGet]
    public async Task<IActionResult> GetAll(int? page, int? pageSize, CancellationToken ct) =>
        Ok(await getOrders.ListForClientAsync(CurrentUserId, new PageRequest(page, pageSize), ct));

    /// <summary>Free orders that any manager can claim, oldest first.</summary>
    [Authorize(Roles = Roles.Manager)]
    [HttpGet("queue")]
    public async Task<IActionResult> GetQueue(int? page, int? pageSize, CancellationToken ct) =>
        Ok(await getOrders.ListQueueAsync(new PageRequest(page, pageSize), ct));

    [Authorize(Roles = Roles.Manager)]
    [HttpPost("{id:int}/claim")]
    public async Task<IActionResult> Claim(int id, [FromServices] ClaimOrderHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.HandleAsync(id, CurrentUserId, ct));

    [Authorize(Roles = Roles.Manager)]
    [HttpGet("managed")]
    public async Task<IActionResult> GetManaged(int? page, int? pageSize, CancellationToken ct) =>
        Ok(await getOrders.ListForManagerAsync(CurrentUserId, new PageRequest(page, pageSize), ct));

    [Authorize(Roles = Roles.Manager)]
    [HttpGet("managed/{id:int}")]
    public async Task<IActionResult> GetManagedById(int id, CancellationToken ct) =>
        OkOrNotFound(await getOrders.GetForManagerAsync(id, CurrentUserId, ct));
}
