namespace GritTrack.Api.Configuration;

/// <summary>Names of the login rules, so controllers and Program.cs never type the string twice.</summary>
public static class AuthPolicies
{
    /// <summary>Needed for everything to do with courses, reading them too.</summary>
    public const string SignedIn = "SignedIn";

    /// <summary>The speed limit on sign in and sign up tries.</summary>
    public const string LoginAttempts = "LoginAttempts";
}
