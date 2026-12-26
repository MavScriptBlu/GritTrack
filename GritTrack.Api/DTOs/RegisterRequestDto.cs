using System.ComponentModel.DataAnnotations;

namespace GritTrack.Api.DTOs;

/// <summary>What the client sends to make a new account.</summary>
public class RegisterRequestDto
{
    // the app checks the same numbers in AccountRules.cs, so change both together
    private const int MinimumPasswordLength = 8;

    // hashing a giant password takes real work, so a limit keeps someone from using that to bog down the API
    private const int MaximumPasswordLength = 128;

    /// <summary>The email they'll sign in with. Spaces around it get trimmed off.</summary>
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "That email doesn't look right.")]
    [StringLength(254, ErrorMessage = "Email can't be longer than 254 characters.")]
    public string Email { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    /// <summary>The password they picked. Required, never logged, and never trimmed (a space can be part of it).</summary>
    [Required(ErrorMessage = "Password is required.")]
    [StringLength(MaximumPasswordLength, MinimumLength = MinimumPasswordLength, ErrorMessage = "Password needs to be {2} to {1} characters.")]
    public string Password { get; set; } = string.Empty;
}
