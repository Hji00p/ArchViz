using ArchViz.Application.Users;
using Microsoft.AspNetCore.Identity;

namespace ArchViz.Infrastructure.Identity;

public sealed class UserDirectory(
    UserManager<AppUser> users) : IUserDirectory
{
    public async Task<bool> IsInRoleAsync(
        string userId,
        string role)
    {
        var user = await users.FindByIdAsync(userId);

        if (user is null)
        {
            return false;
        }

        return await users.IsInRoleAsync(user, role);
    }
}