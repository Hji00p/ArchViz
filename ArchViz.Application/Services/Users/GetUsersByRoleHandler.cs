namespace ArchViz.Application.Users;

/// <summary>
/// Pickers for the UI: managers choose a visualizer to assign or a manager to transfer to.
/// Only these two roles are listed, so clients cannot be enumerated.
/// </summary>
public sealed class GetUsersByRoleHandler(IUserDirectory users)
{
    public async Task<IReadOnlyList<UserSummaryResponse>?> HandleAsync(string role)
    {
        if (role is not (Roles.Manager or Roles.Visualizer))
        {
            return null;
        }

        return await users.ListByRoleAsync(role);
    }
}
