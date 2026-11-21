using ArchViz.Application.Auth;
using Microsoft.AspNetCore.Identity;

namespace ArchViz.Infrastructure.Identity;

public sealed class LoginService(
    UserManager<AppUser> users,
    SignInManager<AppUser> signIn,
    IAccessTokenService tokens) : ILoginService
{
    public async Task<AccessToken?> LoginAsync(
        string email,
        string password)
    {
        var user = await users.FindByEmailAsync(email.Trim());

        if (user is null)
        {
            return null;
        }

        var result = await signIn.CheckPasswordSignInAsync(
            user,
            password,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            return null;
        }

        var roles = await users.GetRolesAsync(user);

        return tokens.Create(
            user.Id,
            user.Email!,
            roles.ToArray());
    }
}