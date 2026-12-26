namespace GritTrack.Api.Configuration;

/// <summary>
/// The "Auth" section of the settings. Everything here lives in appsettings.json except
/// SigningKey: that one is a secret and only ever lives in dotnet user-secrets.
/// </summary>
public class AuthOptions
{
    /// <summary>The name of the settings section these values get read from.</summary>
    public const string SectionName = "Auth";

    /// <summary>True = you have to sign in, and you only see your own courses. False = no accounts at all (for quick testing).</summary>
    public bool Enabled { get; set; }

    /// <summary>Who made the token. The API stamps this on every token and checks it on the way back in.</summary>
    public string Issuer { get; set; } = "GritTrack.Api";

    /// <summary>Who the token is meant for (the app). A token made for something else gets turned away.</summary>
    public string Audience { get; set; } = "GritTrack.Client";

    /// <summary>The key that signs tokens. Secret: user-secrets only.</summary>
    public string? SigningKey { get; set; }

    /// <summary>How long a token works after login. A week, so nobody types their password every hour.</summary>
    public int TokenMinutes { get; set; } = 10080;

    /// <summary>How many sign in and sign up tries one address gets per minute. Slows down password guessing.</summary>
    public int AttemptsPerMinute { get; set; } = 20;
}
