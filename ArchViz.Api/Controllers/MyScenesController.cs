using ArchViz.Application.Scenes;
using ArchViz.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchViz.Api.Controllers;

/// <summary>Work of the visualizer on scenes with an active assignment.</summary>
[Authorize(Roles = Roles.Visualizer)]
[Route("api/scenes/mine")]
public sealed class MyScenesController : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromServices] GetMyScenesHandler handler, CancellationToken ct) =>
        Ok(await handler.HandleAsync(CurrentUserId, ct));

    [HttpGet("{sceneId:int}/requirements")]
    public async Task<IActionResult> GetRequirements(
        int sceneId, [FromServices] GetMySceneRequirementsHandler handler, CancellationToken ct) =>
        OkOrNotFound(await handler.HandleAsync(sceneId, CurrentUserId, ct));

    [HttpPost("{sceneId:int}/assessments")]
    public async Task<IActionResult> SubmitAssessment(
        int sceneId, SubmitSceneAssessmentRequest request,
        [FromServices] SubmitSceneAssessmentHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.HandleAsync(sceneId, CurrentUserId, request, ct), created: true);

    [HttpPost("{sceneId:int}/start")]
    public async Task<IActionResult> StartWork(
        int sceneId, [FromServices] StartSceneWorkHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.HandleAsync(sceneId, CurrentUserId, ct));
}
