using System.Security.Claims;
using ArchViz.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace ArchViz.Api.Controllers;

/// <summary>
/// Shared helpers for controllers: the current user ID and one mapping from
/// handler results to HTTP responses, so every endpoint answers errors the same way.
/// </summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>The "sub" claim of the JWT. [Authorize] guarantees an authenticated user.</summary>
    protected string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The authenticated user has no ID claim.");

    /// <summary>Success becomes 204 No Content, or 201 Created with the new ID when created is true.</summary>
    protected IActionResult ToActionResult(OperationResult result, bool created = false) =>
        result.Status switch
        {
            OperationStatus.Success when created =>
                StatusCode(StatusCodes.Status201Created, new { id = result.Id }),
            OperationStatus.Success => NoContent(),
            _ => ToProblem(result.Status, result.Error)
        };

    /// <summary>Success becomes 200 OK, or 201 Created when created is true, with the value as body.</summary>
    protected IActionResult ToActionResult<T>(OperationResult<T> result, bool created = false) =>
        result.Status switch
        {
            OperationStatus.Success when created =>
                StatusCode(StatusCodes.Status201Created, result.Value),
            OperationStatus.Success => Ok(result.Value),
            _ => ToProblem(result.Status, result.Error)
        };

    private IActionResult ToProblem(OperationStatus status, string? error) =>
        status switch
        {
            OperationStatus.NotFound => NotFound(),
            OperationStatus.Conflict => Problem(error, statusCode: StatusCodes.Status409Conflict),
            OperationStatus.Invalid => Problem(error, statusCode: StatusCodes.Status400BadRequest),
            _ => throw new InvalidOperationException($"Unexpected operation status {status}.")
        };
}
