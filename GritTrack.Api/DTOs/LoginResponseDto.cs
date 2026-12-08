namespace GritTrack.Api.DTOs;

/// <summary>What a successful login returns: the token to send on every write, and when it stops working.</summary>
public class LoginResponseDto
{
    /// <summary>The signed token. Send it as "Bearer (token)" on every create, update and delete.</summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>When the token stops working (UTC). After this, log in again.</summary>
    public DateTime ExpiresAtUtc { get; set; }
}
