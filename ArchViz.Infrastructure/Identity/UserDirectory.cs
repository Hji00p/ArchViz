using ArchViz.Application.Common;
using ArchViz.Application.Users;
using ArchViz.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ArchViz.Infrastructure.Identity;

public sealed class UserDirectory(UserManager<AppUser> users) : IUserDirectory
{
    public async Task<bool> IsInRoleAsync(string userId, string role)
    {
        var user = await users.FindByIdAsync(userId);
        return user is not null && await users.IsInRoleAsync(user, role);
    }

    public async Task<IReadOnlyList<UserSummaryResponse>> ListByRoleAsync(string role)
    {
        var now = DateTimeOffset.UtcNow;
        var members = await users.GetUsersInRoleAsync(role);

        return members
            .Where(user => user.LockoutEnd is null || user.LockoutEnd <= now)
            .OrderBy(user => user.Email)
            .Select(user => new UserSummaryResponse(user.Id, user.Email ?? string.Empty))
            .ToArray();
    }
}

public sealed class UserAdministration(UserManager<AppUser> users, ArchVizDbContext db) : IUserAdministration
{
    public async Task<PagedResponse<UserDetailsResponse>> ListAsync(
        string? search, PageRequest page, CancellationToken cancellationToken)
    {
        var query = users.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToUpperInvariant();
            query = query.Where(user => user.NormalizedEmail!.Contains(normalized));
        }

        var total = await query.CountAsync(cancellationToken);
        var pageUsers = await query
            .OrderBy(user => user.Email)
            .Skip(page.Skip)
            .Take(page.Size)
            .ToListAsync(cancellationToken);

        var items = new List<UserDetailsResponse>(pageUsers.Count);
        foreach (var user in pageUsers)
        {
            items.Add(await ToDetailsAsync(user));
        }

        return new PagedResponse<UserDetailsResponse>(items, page.Page, page.Size, total);
    }

    public async Task<UserDetailsResponse?> GetAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        return user is null ? null : await ToDetailsAsync(user);
    }

    public async Task<IReadOnlyList<string>?> SetRolesAsync(string userId, IReadOnlyCollection<string> roles)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null)
        {
            return null;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        var current = await users.GetRolesAsync(user);
        var removed = await users.RemoveFromRolesAsync(user, current.Except(roles).ToArray());
        var added = removed.Succeeded
            ? await users.AddToRolesAsync(user, roles.Except(current).ToArray())
            : removed;

        if (!added.Succeeded)
        {
            return added.Errors.Select(error => error.Description).ToArray();
        }

        // Role changes must reach the JWT, so the user signs in again.
        await RefreshTokenRevoker.RevokeAllAsync(db, user.Id, DateTimeOffset.UtcNow);
        await transaction.CommitAsync();

        return [];
    }

    public async Task<bool> SetLockoutAsync(string userId, DateTimeOffset? until)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null)
        {
            return false;
        }

        await users.SetLockoutEnabledAsync(user, true);
        await users.SetLockoutEndDateAsync(user, until);

        if (until is not null)
        {
            await RefreshTokenRevoker.RevokeAllAsync(db, user.Id, DateTimeOffset.UtcNow);
        }

        return true;
    }

    private async Task<UserDetailsResponse> ToDetailsAsync(AppUser user) =>
        new(user.Id,
            user.Email ?? string.Empty,
            user.EmailConfirmed,
            user.LockoutEnd is { } end && end > DateTimeOffset.UtcNow,
            (await users.GetRolesAsync(user)).Order().ToArray());
}
