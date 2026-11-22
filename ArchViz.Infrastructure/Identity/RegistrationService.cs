using ArchViz.Application.Auth;
using ArchViz.Application.Users;
using ArchViz.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace ArchViz.Infrastructure.Identity;

/// <summary>Public sign-up always creates a Client; other roles are given by an administrator.</summary>
public sealed class RegistrationService(
    UserManager<AppUser> users,
    IAccountService account,
    ArchVizDbContext db) : IRegistrationService
{
    public async Task<RegistrationResult> RegisterAsync(string email, string password)
    {
        var user = new AppUser
        {
            UserName = email.Trim(),
            Email = email.Trim()
        };

        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            var creationResult = await users.CreateAsync(user, password);
            if (!creationResult.Succeeded)
            {
                return Failed(creationResult);
            }

            var roleResult = await users.AddToRoleAsync(user, Roles.Client);
            if (!roleResult.Succeeded)
            {
                return Failed(roleResult);
            }

            await transaction.CommitAsync();
        }

        await account.SendEmailConfirmationAsync(user.Id);

        return new RegistrationResult(true, user.Id, []);
    }

    private static RegistrationResult Failed(IdentityResult result) =>
        new(false, null, result.Errors.Select(error => error.Description).ToArray());
}
