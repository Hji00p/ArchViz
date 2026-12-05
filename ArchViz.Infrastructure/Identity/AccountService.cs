using System.Net;
using System.Text;
using ArchViz.Application.Auth;
using ArchViz.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;

namespace ArchViz.Infrastructure.Identity;

/// <summary>
/// Email confirmation and password reset. Identity creates one-time tokens; they are
/// Base64Url-encoded so they survive being put into a link. The frontend page opens the
/// link and calls the matching API endpoint with the token.
/// </summary>
public sealed class AccountService(
    UserManager<AppUser> users,
    IEmailSender email,
    ArchVizDbContext db,
    IConfiguration configuration) : IAccountService
{
    public async Task SendEmailConfirmationAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        if (user?.Email is null || user.EmailConfirmed)
        {
            return;
        }

        var token = Encode(await users.GenerateEmailConfirmationTokenAsync(user));
        var link = $"{FrontendUrl()}/confirm-email?userId={Uri.EscapeDataString(user.Id)}&token={token}";

        await email.SendAsync(user.Email, "Confirm your Planlight email",
            $"<p>Confirm your email by opening <a href=\"{WebUtility.HtmlEncode(link)}\">this link</a>.</p>",
            CancellationToken.None);
    }

    public async Task<AccountResult> ConfirmEmailAsync(string userId, string token)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null || Decode(token) is not { } decoded)
        {
            return new AccountResult(false, ["The confirmation link is invalid."]);
        }

        return ToResult(await users.ConfirmEmailAsync(user, decoded));
    }

    public async Task SendPasswordResetAsync(string emailAddress)
    {
        var user = await users.FindByEmailAsync(emailAddress.Trim());
        if (user?.Email is null)
        {
            return;
        }

        var token = Encode(await users.GeneratePasswordResetTokenAsync(user));
        var link = $"{FrontendUrl()}/reset-password?email={Uri.EscapeDataString(user.Email)}&token={token}";

        await email.SendAsync(user.Email, "Reset your Planlight password",
            $"<p>Set a new password by opening <a href=\"{WebUtility.HtmlEncode(link)}\">this link</a>. " +
            "If you did not ask for it, ignore this email.</p>",
            CancellationToken.None);
    }

    public async Task<AccountResult> ResetPasswordAsync(string emailAddress, string token, string newPassword)
    {
        var user = await users.FindByEmailAsync(emailAddress.Trim());
        if (user is null || Decode(token) is not { } decoded)
        {
            return new AccountResult(false, ["The reset link is invalid or expired."]);
        }

        var result = await users.ResetPasswordAsync(user, decoded, newPassword);
        if (result.Succeeded)
        {
            // Old sessions should not survive a password reset. Refresh tokens live in their
            // own table, so the security stamp alone does not end them.
            await users.UpdateSecurityStampAsync(user);
            await RefreshTokenRevoker.RevokeAllAsync(db, user.Id, DateTimeOffset.UtcNow);
        }

        return ToResult(result);
    }

    private string FrontendUrl() =>
        (configuration["App:FrontendBaseUrl"] ?? "http://localhost:5173").TrimEnd('/');

    private static string Encode(string token) =>
        WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    private static string? Decode(string token)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static AccountResult ToResult(IdentityResult result) =>
        result.Succeeded
            ? AccountResult.Success
            : new AccountResult(false, result.Errors.Select(error => error.Description).ToArray());
}
