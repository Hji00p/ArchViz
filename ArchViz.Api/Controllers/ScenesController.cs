using ArchViz.Application.Estimation;
using ArchViz.Application.Scenes;
using ArchViz.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchViz.Api.Controllers;

/// <summary>Scene planning by the order manager. The order client may only read the scene list.</summary>
[Authorize]
[Route("api/orders/{orderId:int}/scenes")]
public sealed class ScenesController : ApiControllerBase
{
    [Authorize(Roles = Roles.Manager)]
    [HttpPost]
    public async Task<IActionResult> Create(
        int orderId, CreateSceneRequest request, [FromServices] CreateSceneHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.HandleAsync(orderId, request.Name, CurrentUserId, ct), created: true);

    [Authorize(Roles = Roles.Manager + "," + Roles.Client)]
    [HttpGet]
    public async Task<IActionResult> GetByOrderId(
        int orderId, [FromServices] GetOrderScenesHandler handler, CancellationToken ct) =>
        OkOrNotFound(await handler.HandleAsync(orderId, CurrentUserId, ct));

    [Authorize(Roles = Roles.Manager)]
    [HttpPost("{sceneId:int}/assignments")]
    public async Task<IActionResult> AssignVisualizer(
        int orderId, int sceneId, AssignVisualizerRequest request,
        [FromServices] AssignVisualizerHandler handler, CancellationToken ct) =>
        ToActionResult(
            await handler.HandleAsync(orderId, sceneId, request.VisualizerId, CurrentUserId, ct),
            created: true);

    [Authorize(Roles = Roles.Manager)]
    [HttpPost("{sceneId:int}/requirements")]
    public async Task<IActionResult> AddRequirements(
        int orderId, int sceneId, AddSceneRequirementsRequest request,
        [FromServices] AddSceneRequirementsHandler handler, CancellationToken ct) =>
        ToActionResult(
            await handler.HandleAsync(orderId, sceneId, request.Requirements, CurrentUserId, ct),
            created: true);

    /// <summary>Latest assessment with its saved prediction. Does not run the ML model.</summary>
    [Authorize(Roles = Roles.Manager)]
    [HttpGet("{sceneId:int}/assessment")]
    public async Task<IActionResult> GetAssessment(
        int orderId, int sceneId, [FromServices] GetSceneAssessmentHandler handler, CancellationToken ct) =>
        OkOrNotFound(await handler.HandleAsync(orderId, sceneId, CurrentUserId, ct));

    /// <summary>Runs the active ML model once and saves the prediction; repeated calls return the same one.</summary>
    [Authorize(Roles = Roles.Manager)]
    [HttpPost("{sceneId:int}/predictions")]
    public async Task<IActionResult> SavePrediction(
        int orderId, int sceneId, [FromServices] SaveScenePredictionHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.HandleAsync(orderId, sceneId, CurrentUserId, ct));

    [Authorize(Roles = Roles.Manager)]
    [HttpPost("{sceneId:int}/plan-approvals")]
    public async Task<IActionResult> ApprovePlan(
        int orderId, int sceneId, ApproveScenePlanRequest request,
        [FromServices] ApproveScenePlanHandler handler, CancellationToken ct) =>
        ToActionResult(
            await handler.HandleAsync(
                orderId, sceneId, CurrentUserId,
                request.PredictionId, request.ApprovedHours, request.AdjustmentReason, ct),
            created: true);

    /// <summary>Removes an unfinished scene from the order; the order can then complete without it.</summary>
    [Authorize(Roles = Roles.Manager)]
    [HttpPost("{sceneId:int}/cancel")]
    public async Task<IActionResult> Cancel(
        int orderId, int sceneId, CancelSceneRequest request,
        [FromServices] CancelSceneHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.HandleAsync(orderId, sceneId, CurrentUserId, request.Reason, ct));
}
