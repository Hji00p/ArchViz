using ArchViz.Application.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ArchViz.Infrastructure.Identity;

public static class RoleSeeder
{
    /// <summary>
    /// Creates the four roles. When Seed:AdminEmail is configured and that user exists,
    /// it also gives the user the Admin role, so the first administrator does not need SQL.
    /// </summary>
    public static async Task SeedAsync(
        RoleManager<IdentityRole> roleManager,
        UserManager<AppUser> userManager,
        IConfiguration configuration,
        ILogger logger)
    {
        foreach (var role in Roles.All)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(", ", result.Errors.Select(error => error.Description)));
            }
        }

        var adminEmail = configuration["Seed:AdminEmail"];
        if (string.IsNullOrWhiteSpace(adminEmail))
        {
            return;
        }

        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            logger.LogWarning("Seed:AdminEmail is set, but no user with that email exists. Register it first.");
            return;
        }

        if (!await userManager.IsInRoleAsync(admin, Roles.Admin))
        {
            await userManager.AddToRoleAsync(admin, Roles.Admin);
            logger.LogInformation("Gave the Admin role to the configured administrator.");
        }
    }
}
