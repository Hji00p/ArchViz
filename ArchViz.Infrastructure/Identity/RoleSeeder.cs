using ArchViz.Application.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ArchViz.Infrastructure.Identity;

/// <summary>Runs in Development only (see Program.cs).</summary>
public static class RoleSeeder
{
    /// <summary>One demo account per role, created when Seed:DemoPassword is configured.</summary>
    private static readonly (string Email, string Role)[] DemoUsers =
    [
        ("admin@archviz.local", Roles.Admin),
        ("manager@archviz.local", Roles.Manager),
        ("visualizer@archviz.local", Roles.Visualizer),
        ("client@archviz.local", Roles.Client)
    ];

    /// <summary>
    /// Creates the four roles. When Seed:AdminEmail is configured and that user exists,
    /// it also gives the user the Admin role, so the first administrator does not need SQL.
    /// When Seed:DemoPassword is configured, it creates the demo accounts.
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

        await SeedDemoUsersAsync(userManager, configuration["Seed:DemoPassword"], logger);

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

    /// <summary>
    /// Creates missing demo accounts with confirmed emails and their role. Existing accounts
    /// keep their password; only a missing role is added back. The password lives in User Secrets,
    /// never in code, and must meet the Identity password rules.
    /// </summary>
    private static async Task SeedDemoUsersAsync(
        UserManager<AppUser> userManager, string? password, ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        foreach (var (email, role) in DemoUsers)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                user = new AppUser { UserName = email, Email = email, EmailConfirmed = true };
                var created = await userManager.CreateAsync(user, password);
                if (!created.Succeeded)
                {
                    logger.LogWarning("Could not create demo user {Email}: {Errors}", email,
                        string.Join(" ", created.Errors.Select(error => error.Description)));
                    continue;
                }

                logger.LogInformation("Created demo user {Email} ({Role}).", email, role);
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }
        }
    }
}
