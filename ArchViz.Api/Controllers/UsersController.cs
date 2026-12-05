using ArchViz.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchViz.Api.Controllers;

/// <summary>User pickers for managers: whom to assign a scene or transfer an order to.</summary>
[Authorize(Roles = Roles.Manager + "," + Roles.Admin)]
[Route("api/users")]
public sealed class UsersController : ApiControllerBase
{
    /// <summary>Active users of the role. Only Manager and Visualizer can be listed.</summary>
    [HttpGet]
    public async Task<IActionResult> GetByRole(
        [FromQuery] string role, [FromServices] GetUsersByRoleHandler handler)
    {
        var users = await handler.HandleAsync(role);
        return users is null
            ? Problem("Use role=Manager or role=Visualizer.", statusCode: StatusCodes.Status400BadRequest)
            : Ok(users);
    }
}
