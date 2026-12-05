using ArchViz.Application.Common;
using ArchViz.Application.Estimation;
using ArchViz.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchViz.Api.Controllers;

/// <summary>Administration: users and roles, ML model versions, and the audit trail.</summary>
[Authorize(Roles = Roles.Admin)]
[Route("api/admin")]
public sealed class AdminController : ApiControllerBase
{
    [HttpGet("users")]
    public async Task<IActionResult> ListUsers(
        string? search, int? page, int? pageSize,
        [FromServices] UserAdministrationHandler handler, CancellationToken ct) =>
        Ok(await handler.ListAsync(search, new PageRequest(page, pageSize), ct));

    [HttpGet("users/{userId}")]
    public async Task<IActionResult> GetUser(string userId, [FromServices] UserAdministrationHandler handler) =>
        OkOrNotFound(await handler.GetAsync(userId));

    /// <summary>Replaces all roles. The user's sessions end, so the next sign-in carries the new roles.</summary>
    [HttpPut("users/{userId}/roles")]
    public async Task<IActionResult> SetRoles(
        string userId, SetUserRolesRequest request, [FromServices] UserAdministrationHandler handler) =>
        ToActionResult(await handler.SetRolesAsync(userId, request.Roles, CurrentUserId));

    /// <summary>Blocks sign-in until the given time, or unblocks when Until is null.</summary>
    [HttpPut("users/{userId}/lockout")]
    public async Task<IActionResult> SetLockout(
        string userId, SetUserLockoutRequest request, [FromServices] UserAdministrationHandler handler) =>
        ToActionResult(await handler.SetLockoutAsync(userId, request.Until, CurrentUserId));

    [HttpGet("ml-models")]
    public async Task<IActionResult> ListModels([FromServices] ModelVersionsHandler handler, CancellationToken ct) =>
        Ok(await handler.ListAsync(ct));

    /// <summary>Registers a trained model ZIP that is already in the API output folder.</summary>
    [HttpPost("ml-models")]
    public async Task<IActionResult> RegisterModel(
        RegisterModelVersionRequest request, [FromServices] ModelVersionsHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.RegisterAsync(request, ct), created: true);

    /// <summary>Makes this version the one used for new predictions.</summary>
    [HttpPost("ml-models/{modelVersionId:int}/activate")]
    public async Task<IActionResult> ActivateModel(
        int modelVersionId, [FromServices] ModelVersionsHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.ActivateAsync(modelVersionId, ct));

    /// <summary>Saved changes of business entities, newest first. Filter by type (e.g. Scene) and ID.</summary>
    [HttpGet("audit")]
    public async Task<IActionResult> GetAudit(
        string? entityType, string? entityId, int? page, int? pageSize,
        [FromServices] GetAuditLogHandler handler, CancellationToken ct) =>
        Ok(await handler.HandleAsync(entityType, entityId, new PageRequest(page, pageSize), ct));
}
