namespace GritTrack.Api.DTOs;

/// <summary>What signing in (or signing up) returns: who you are, the token to send on every request, and when it stops working.</summary>
public class LoginResponseDto
{
    /// <summary>The account's id. The app uses it to keep each person's saved files apart on the phone.</summary>
    public Guid AccountId { get; set; }

    /// <summary>The email on the account, the way it got saved.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>The signed token. Send it as "Bearer (token)" on every course request.</summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>When the token stops working (UTC). After this, log in again.</summary>
    public DateTime ExpiresAtUtc { get; set; }
}
