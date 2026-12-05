using System.ComponentModel.DataAnnotations;

namespace ArchViz.Application.Auth;

public record RegisterRequest(
    [Required]
    [EmailAddress]
    string Email,

    [Required]
    string Password);