using System.Security.Cryptography;
using System.Text;
using ArchViz.Application.Auth;
using ArchViz.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ArchViz.Infrastructure.Identity;

public sealed class LoginService(
    UserManager<AppUser> users,
    SignInManager<AppUser> signIn,
    IAccessTokenService tokens,
    ArchVizDbContext db,
    IConfiguration configuration) : ILoginService
{
    public async Task<AuthTokens?> LoginAsync(string email, string password)
    {
        var user = await users.FindByEmailAsync(email.Trim());
        if (user is null)
        {
            return null;
        }

        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            return null;
        }

        if (configuration.GetValue<bool>("Auth:RequireConfirmedEmail") && !user.EmailConfirmed)
        {
            return null;
        }

        var (refreshToken, hash) = NewRefreshToken();
        return await IssueAsync(user, refreshToken, hash);
    }

    public async Task<AuthTokens?> RefreshAsync(string refreshToken)
    {
        var now = DateTimeOffset.UtcNow;
        var hash = Hash(refreshToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(token => token.TokenHash == hash);
        if (stored is null)
        {
            return null;
        }

        if (!stored.IsActive(now))
        {
            // A rotated token was used again: someone else may have a copy.
            // Revoke every session of the user as a precaution.
            if (stored.ReplacedByTokenHash is not null)
            {
                await RefreshTokenRevoker.RevokeAllAsync(db, stored.UserId, now);
            }

            return null;
        }

        var user = await users.FindByIdAsync(stored.UserId);
        if (user is null || await users.IsLockedOutAsync(user))
        {
            return null;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        // Two requests may arrive with the same token at once (two tabs, a retry).
        // The conditional UPDATE lets only one of them rotate it; the other gets 401.
        var (newToken, newHash) = NewRefreshToken();
        var rotated = await db.RefreshTokens
            .Where(token => token.Id == stored.Id && token.RevokedAt == null && token.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(token => token.RevokedAt, now)
                .SetProperty(token => token.ReplacedByTokenHash, newHash));

        if (rotated == 0)
        {
            return null;
        }

        var tokens = await IssueAsync(user, newToken, newHash);
        await transaction.CommitAsync();

        return tokens;
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var hash = Hash(refreshToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(token => token.TokenHash == hash);
        if (stored is not null)
        {
            stored.Revoke(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }
    }

    private async Task<AuthTokens> IssueAsync(AppUser user, string refreshToken, string hash)
    {
        var roles = await users.GetRolesAsync(user);
        var access = tokens.Create(user.Id, user.Email!, roles.ToArray());

        var days = configuration.GetValue<int?>("Jwt:RefreshTokenDays") ?? 14;
        var refreshExpiresAt = DateTimeOffset.UtcNow.AddDays(days);

        db.RefreshTokens.Add(new RefreshToken(user.Id, hash, refreshExpiresAt));
        await db.SaveChangesAsync();

        return new AuthTokens(access.Token, access.ExpiresAt, refreshToken, refreshExpiresAt);
    }

    private static (string Token, string Hash) NewRefreshToken()
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        return (token, Hash(token));
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

internal static class RefreshTokenRevoker
{
    public static Task RevokeAllAsync(ArchVizDbContext db, string userId, DateTimeOffset now) =>
        db.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.RevokedAt, now));
}
