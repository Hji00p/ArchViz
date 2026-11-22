using ArchViz.Application.Common;

namespace ArchViz.Application.Users;

/// <summary>
/// Admin operations on users. An administrator cannot remove their own Admin role or block
/// themselves, so the system cannot lose its last administrator by accident.
/// </summary>
public sealed class UserAdministrationHandler(IUserAdministration users)
{
    public Task<PagedResponse<UserDetailsResponse>> ListAsync(
        string? search, PageRequest page, CancellationToken cancellationToken) =>
        users.ListAsync(search, page, cancellationToken);

    public Task<UserDetailsResponse?> GetAsync(string userId) => users.GetAsync(userId);

    public async Task<OperationResult> SetRolesAsync(
        string userId, IReadOnlyCollection<string> roles, string currentAdminId)
    {
        var unknown = roles.Except(Roles.All, StringComparer.Ordinal).ToArray();
        if (unknown.Length > 0)
        {
            return OperationResult.Invalid(
                $"Unknown roles: {string.Join(", ", unknown)}. Allowed: {string.Join(", ", Roles.All)}.");
        }

        if (userId == currentAdminId && !roles.Contains(Roles.Admin))
        {
            return OperationResult.Conflict("You cannot remove the Admin role from yourself.");
        }

        var errors = await users.SetRolesAsync(userId, roles.Distinct().ToArray());
        return errors switch
        {
            null => OperationResult.NotFound(),
            { Count: 0 } => OperationResult.Success(),
            _ => OperationResult.Invalid(string.Join(" ", errors))
        };
    }

    public async Task<OperationResult> SetLockoutAsync(
        string userId, DateTimeOffset? until, string currentAdminId)
    {
        if (userId == currentAdminId && until is not null)
        {
            return OperationResult.Conflict("You cannot block yourself.");
        }

        if (until is not null && until <= DateTimeOffset.UtcNow)
        {
            return OperationResult.Invalid("The block end must be in the future, or null to unblock.");
        }

        return await users.SetLockoutAsync(userId, until)
            ? OperationResult.Success()
            : OperationResult.NotFound();
    }
}
