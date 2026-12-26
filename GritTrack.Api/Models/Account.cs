namespace GritTrack.Api.Models;

/// <summary>One person who signed up. The password itself is never kept, only the scrambled version of it.</summary>
public class Account
{
    /// <summary>A random id, not 1, 2, 3. It can never get reused, so nobody ends up owning somebody else's old courses.</summary>
    public Guid Id { get; set; }

    /// <summary>The email they sign in with. Always saved trimmed and lower case, so "Blu@x.com" and "blu@x.com" are one account.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>The scrambled password. It only goes one way: you can check a guess against it, but never read it back.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>When they signed up (UTC).</summary>
    public DateTime CreatedAt { get; set; }
}
