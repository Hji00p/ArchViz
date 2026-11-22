using System.Security.Claims;
using ArchViz.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchViz.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController(
    IRegistrationService registration,
    ILoginService login,
    IAccountService account) : ApiControllerBase
{
    /// <summary>Public sign-up as Client. A confirmation email is sent (logged in Development).</summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var result = await registration.RegisterAsync(request.Email, request.Password);
        return result.Succeeded
            ? Ok(new { userId = result.UserId })
            : Problem(string.Join(" ", result.Errors), statusCode: StatusCodes.Status400BadRequest);
    }

    /// <summary>Returns a short-lived access token and a long-lived refresh token.</summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var tokens = await login.LoginAsync(request.Email, request.Password);
        return tokens is null
            ? Problem("Invalid email or password, or the account is locked.", statusCode: StatusCodes.Status401Unauthorized)
            : Ok(tokens);
    }

    /// <summary>Exchanges a refresh token for a new pair. The old refresh token stops working.</summary>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshTokenRequest request)
    {
        var tokens = await login.RefreshAsync(request.RefreshToken);
        return tokens is null
            ? Problem("The refresh token is invalid, expired, or revoked.", statusCode: StatusCodes.Status401Unauthorized)
            : Ok(tokens);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshTokenRequest request)
    {
        await login.LogoutAsync(request.RefreshToken);
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me() => Ok(new
    {
        userId = CurrentUserId,
        email = User.FindFirstValue(ClaimTypes.Email),
        roles = User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToArray()
    });

    [Authorize]
    [HttpPost("confirm-email/send")]
    public async Task<IActionResult> SendEmailConfirmation()
    {
        await account.SendEmailConfirmationAsync(CurrentUserId);
        return NoContent();
    }

    [HttpPost("confirm-email")]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request) =>
        ToResponse(await account.ConfirmEmailAsync(request.UserId, request.Token));

    /// <summary>Always 204, whether or not the email is registered.</summary>
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
    {
        await account.SendPasswordResetAsync(request.Email);
        return NoContent();
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request) =>
        ToResponse(await account.ResetPasswordAsync(request.Email, request.Token, request.NewPassword));

    private IActionResult ToResponse(AccountResult result) =>
        result.Succeeded
            ? NoContent()
            : Problem(string.Join(" ", result.Errors), statusCode: StatusCodes.Status400BadRequest);
}
