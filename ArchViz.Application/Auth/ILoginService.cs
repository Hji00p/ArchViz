namespace ArchViz.Application.Auth;

/// <summary>
/// The access token is a short-lived JWT for API calls. The refresh token is a long random
/// string that gets a new pair of tokens; every use replaces it (rotation), and a reused
/// old token revokes the whole chain because it was probably stolen.
/// </summary>
public sealed record AuthTokens(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);

public interface ILoginService
{
    /// <summary>Null when the email or password is wrong, the user is locked, or the email is unconfirmed but required.</summary>
    Task<AuthTokens?> LoginAsync(string email, string password);

    Task<AuthTokens?> RefreshAsync(string refreshToken);

    /// <summary>Revokes the refresh token, so it can no longer get new access tokens.</summary>
    Task LogoutAsync(string refreshToken);
}

public sealed record AccountResult(bool Succeeded, IReadOnlyList<string> Errors)
{
    public static AccountResult Success { get; } = new(true, []);
}

/// <summary>Email confirmation and password reset by emailed tokens.</summary>
public interface IAccountService
{
    Task SendEmailConfirmationAsync(string userId);

    Task<AccountResult> ConfirmEmailAsync(string userId, string token);

    /// <summary>Always completes the same way so nobody can test which emails are registered.</summary>
    Task SendPasswordResetAsync(string email);

    Task<AccountResult> ResetPasswordAsync(string email, string token, string newPassword);
}

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken);
}
