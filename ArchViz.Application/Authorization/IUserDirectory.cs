namespace ArchViz.Application.Users;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Visualizer = "Visualizer";
    public const string Client = "Client";

    public static readonly IReadOnlyList<string> All = [Admin, Manager, Visualizer, Client];
}

public sealed record UserSummaryResponse(string Id, string Email);

public sealed record UserDetailsResponse(
    string Id, string Email, bool EmailConfirmed, bool IsLockedOut, IReadOnlyList<string> Roles);

/// <summary>Read-only questions about users that business handlers ask.</summary>
public interface IUserDirectory
{
    Task<bool> IsInRoleAsync(string userId, string role);

    /// <summary>Active (not locked) users of a role, for pickers in the UI.</summary>
    Task<IReadOnlyList<UserSummaryResponse>> ListByRoleAsync(string role);
}

/// <summary>User management for administrators.</summary>
public interface IUserAdministration
{
    Task<Common.PagedResponse<UserDetailsResponse>> ListAsync(
        string? search, Common.PageRequest page, CancellationToken cancellationToken);

    Task<UserDetailsResponse?> GetAsync(string userId);

    /// <summary>Replaces all roles of the user. Returns errors, or an empty list on success.</summary>
    Task<IReadOnlyList<string>?> SetRolesAsync(string userId, IReadOnlyCollection<string> roles);

    /// <summary>Blocks sign-in until the date and revokes refresh tokens; null unblocks.</summary>
    Task<bool> SetLockoutAsync(string userId, DateTimeOffset? until);
}
