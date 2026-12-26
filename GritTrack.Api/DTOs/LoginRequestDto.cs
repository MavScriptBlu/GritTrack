using System.ComponentModel.DataAnnotations;

namespace GritTrack.Api.DTOs;

/// <summary>What the client sends to log in.</summary>
public class LoginRequestDto
{
    /// <summary>The email they signed up with. Required.</summary>
    [Required(ErrorMessage = "Email is required.")]
    [StringLength(254, ErrorMessage = "Email can't be longer than 254 characters.")]
    public string Email { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    /// <summary>The password typed in. Required, and never logged.</summary>
    [Required(ErrorMessage = "Password is required.")]
    [StringLength(128, ErrorMessage = "Password can't be longer than 128 characters.")]
    public string Password { get; set; } = string.Empty;
}
