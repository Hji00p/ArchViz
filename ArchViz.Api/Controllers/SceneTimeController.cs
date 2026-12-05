using ArchViz.Application.Scenes;
using ArchViz.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchViz.Api.Controllers;

[Authorize]
public sealed class SceneTimeController : ApiControllerBase
{
    [Authorize(Roles = Roles.Visualizer)]
    [HttpGet("api/scenes/mine/{sceneId:int}/time-entries")]
    public async Task<IActionResult> GetOwn(
        int sceneId, [FromServices] GetSceneTimeHandler handler, CancellationToken ct)
    {
        var entries = await handler.GetOwnAsync(sceneId, CurrentUserId, ct);
        return entries is null ? NotFound() : Ok(entries);
    }

    [Authorize(Roles = Roles.Visualizer)]
    [HttpPost("api/scenes/mine/{sceneId:int}/time-entries")]
    public async Task<IActionResult> Add(
        int sceneId, TimeEntryInput input, [FromServices] SaveTimeEntryHandler handler, CancellationToken ct)
    {
        var result = await handler.AddAsync(sceneId, CurrentUserId, input, ct);
        return ToActionResult(result, created: true);
    }

    [Authorize(Roles = Roles.Visualizer)]
    [HttpPut("api/scenes/mine/{sceneId:int}/time-entries/{entryId:int}")]
    public async Task<IActionResult> Edit(
        int sceneId, int entryId, TimeEntryInput input,
        [FromServices] SaveTimeEntryHandler handler, CancellationToken ct)
    {
        var result = await handler.EditAsync(sceneId, entryId, CurrentUserId, input, ct);
        return ToActionResult(result);
    }

    [Authorize(Roles = Roles.Manager)]
    [HttpGet("api/orders/{orderId:int}/scenes/{sceneId:int}/time-summary")]
    public async Task<IActionResult> GetSummary(
        int orderId, int sceneId, [FromServices] GetSceneTimeHandler handler, CancellationToken ct)
    {
        var summary = await handler.GetSummaryAsync(orderId, sceneId, CurrentUserId, ct);
        return summary is null ? NotFound() : Ok(summary);
    }
}
