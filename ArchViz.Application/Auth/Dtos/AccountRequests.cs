using System.ComponentModel.DataAnnotations;

namespace ArchViz.Application.Auth;

public sealed record RefreshTokenRequest([Required] string RefreshToken);

public sealed record ConfirmEmailRequest([Required] string UserId, [Required] string Token);

public sealed record ForgotPasswordRequest([Required, EmailAddress] string Email);

public sealed record ResetPasswordRequest(
    [Required, EmailAddress] string Email,
    [Required] string Token,
    [Required] string NewPassword);
