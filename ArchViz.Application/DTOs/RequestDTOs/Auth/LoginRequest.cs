using System.ComponentModel.DataAnnotations;

namespace ArchViz.Application.Auth;

public record LoginRequest(
    [Required]
    [EmailAddress]
    string Email,

    [Required]
    string Password);