namespace GritTrack.Services.Api
{
    /// <summary>
    /// Everything about being logged in. PageModels use this instead of
    /// touching tokens, storage or the login page themselves.
    /// </summary>
    public interface IAuthService
    {
        /// <summary>True while there's a token that hasn't run out.</summary>
        bool IsSignedIn { get; }

        /// <summary>The email of who is signed in, or an empty string when nobody is.</summary>
        string Email { get; }

        /// <summary>
        /// Which account is signed in, or null when nobody is. everything saved on the phone gets sorted by this.
        /// it stays put when the token runs out (IsSignedIn doesn't), so offline mode keeps working until they sign out.
        /// </summary>
        Guid? AccountId { get; }

        /// <summary>Raised whenever someone signs in or out, so screens can update.</summary>
        event EventHandler? SignInChanged;

        /// <summary>Loads a saved login from secure storage. call once at startup.</summary>
        Task RestoreAsync();

        /// <summary>The token to send to the API, or null when signed out or expired.</summary>
        Task<string?> GetTokenAsync();

        /// <summary>
        /// Asks the API to log in. throws ApiValidationException for a wrong
        /// email or password, ApiRequestException if the server can't be reached.
        /// </summary>
        Task SignInAsync(string email, string password);

        /// <summary>
        /// Makes a new account and signs right in to it. throws ApiValidationException when the
        /// email is taken, ApiRequestException if the server can't be reached.
        /// </summary>
        Task RegisterAsync(string email, string password);

        /// <summary>Forgets the saved login and signs out.</summary>
        Task SignOutAsync();

        /// <summary>Opens the login page and waits. true = signed in, false = they backed out.</summary>
        Task<bool> RequestLoginAsync();

        /// <summary>The login page calls this when it is done, so the waiting write can go on.</summary>
        void CompleteLogin(bool signedIn);

        /// <summary>
        /// Runs a write. if the server says "log in first" it opens the login page, and once
        /// they sign in, runs the same write again. so a logged-out save just continues after login.
        /// </summary>
        Task<T> RunWriteAsync<T>(Func<Task<T>> write);
    }
}
