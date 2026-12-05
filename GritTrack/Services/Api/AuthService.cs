using System.Net.Http.Json;

namespace GritTrack.Services.Api
{
    /// <summary>
    /// Keeps the login token in SecureStorage (the phone/PC's protected store), never in plain preferences or a file.
    /// the token is a "key card" the API gave us at login; BearerTokenHandler shows it on every request.
    /// </summary>
    public class AuthService : IAuthService
    {
        // /* ---------- setup ---------- */

        /// <summary>The name of the HttpClient used for login calls (set up in MauiProgram.cs).</summary>
        public const string HttpClientName = "GritTrackAuth";

        // the names the login is saved under in secure storage
        private const string TokenKey = "grittrack_token";
        private const string ExpiresKey = "grittrack_token_expires";
        private const string UserNameKey = "grittrack_user";

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly INavigationService _navigation;

        // a copy kept in memory too, so the app still works if secure storage
        // isn't available on this machine
        private string? _token;
        private DateTime _expiresAtUtc;
        private TaskCompletionSource<bool>? _pendingLogin;

        /// <summary>Dependency injection hands over the HttpClient factory (for the login call) and navigation (to open the login page).</summary>
        public AuthService(IHttpClientFactory httpClientFactory, INavigationService navigation)
        {
            _httpClientFactory = httpClientFactory;
            _navigation = navigation;
        }

        // /* ---------- who's signed in ---------- */

        /// <summary>Raised whenever someone signs in or out.</summary>
        public event EventHandler? SignInChanged;

        /// <summary>True while there's a token that hasn't run out.</summary>
        public bool IsSignedIn => _token is not null && _expiresAtUtc > DateTime.UtcNow;

        /// <summary>Who is signed in, or an empty string when nobody is.</summary>
        public string UserName { get; private set; } = string.Empty;

        // /* ---------- signing in and out ---------- */

        /// <summary>Loads the saved login from secure storage. an expired or missing one starts signed out.</summary>
        public async Task RestoreAsync()
        {
            try
            {
                string? token = await SecureStorage.Default.GetAsync(TokenKey);
                string? expires = await SecureStorage.Default.GetAsync(ExpiresKey);
                string? userName = await SecureStorage.Default.GetAsync(UserNameKey);

                if (token is not null && DateTime.TryParse(expires, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime expiresAtUtc))
                {
                    _token = token;
                    _expiresAtUtc = expiresAtUtc;
                    UserName = userName ?? string.Empty;
                }
            }
            catch (Exception)
            {
                // secure storage can be missing or locked. start signed out
            }

            if (!IsSignedIn)
                await ClearAsync();
            else
                SignInChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>The token, or null when signed out or it ran out.</summary>
        public Task<string?> GetTokenAsync() => Task.FromResult(IsSignedIn ? _token : null);

        /// <summary>Sends the login to the API and saves the token it hands back. the password is never saved.</summary>
        public async Task SignInAsync(string userName, string password)
        {
            HttpClient client = _httpClientFactory.CreateClient(HttpClientName);
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "api/auth/login")
            {
                Content = JsonContent.Create(new LoginRequest { UserName = userName, Password = password }, options: ApiResponseReader.JsonOptions)
            };

            using HttpResponseMessage response = await ApiResponseReader.SendAsync(client, request);

            // 401 here means a wrong user name or password, not "log in first"
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                throw new ApiValidationException(new[] { "User name or password is wrong." });

            // 404 means the auth endpoint itself isn't available (Auth:Enabled is false)
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                throw new ApiRequestException("Authentication is turned off on the server. Writes don't need a login right now.");

            await ApiResponseReader.EnsureSuccessAsync(response);

            LoginResponse? login = await response.Content.ReadFromJsonAsync<LoginResponse>(ApiResponseReader.JsonOptions);
            if (login is null || string.IsNullOrWhiteSpace(login.Token))
                throw new ApiRequestException("The server answered, but not with a login. Try again.");

            _token = login.Token;
            _expiresAtUtc = login.ExpiresAtUtc.ToUniversalTime();
            UserName = userName.Trim();

            try
            {
                await SecureStorage.Default.SetAsync(TokenKey, _token);
                await SecureStorage.Default.SetAsync(ExpiresKey, _expiresAtUtc.ToString("O"));
                await SecureStorage.Default.SetAsync(UserNameKey, UserName);
            }
            catch (Exception)
            {
                // couldn't save it for next time. the login still works for this run
            }

            SignInChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Forgets the token everywhere it was kept.</summary>
        public async Task SignOutAsync()
        {
            await ClearAsync();
        }

        // /* ---------- the login page ---------- */

        /// <summary>Opens the login page and waits until it calls CompleteLogin.</summary>
        public async Task<bool> RequestLoginAsync()
        {
            // a login that was left open gets cancelled, so nothing waits forever
            _pendingLogin?.TrySetResult(false);

            TaskCompletionSource<bool> pending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pendingLogin = pending;

            await _navigation.GoToAsync(Routes.Login);
            return await pending.Task;
        }

        /// <summary>Lets whoever is waiting on RequestLoginAsync know how the login went.</summary>
        public void CompleteLogin(bool signedIn)
        {
            _pendingLogin?.TrySetResult(signedIn);
            _pendingLogin = null;
        }

        /// <summary>Runs a write, and if the server wants a login first, asks for one and tries the write once more.</summary>
        public async Task<T> RunWriteAsync<T>(Func<Task<T>> write)
        {
            try
            {
                return await write();
            }
            catch (AuthenticationRequiredException)
            {
                // no token, or an old one the server turned down: forget it, ask for a new login
                await ClearAsync();

                if (!await RequestLoginAsync())
                    throw new LoginCancelledException();

                return await write();
            }
        }

        // /* ---------- helpers ---------- */

        /// <summary>Wipes the token from memory and secure storage, and tells screens if someone was signed in.</summary>
        private async Task ClearAsync()
        {
            bool wasSignedIn = _token is not null;

            _token = null;
            _expiresAtUtc = DateTime.MinValue;
            UserName = string.Empty;

            try
            {
                SecureStorage.Default.Remove(TokenKey);
                SecureStorage.Default.Remove(ExpiresKey);
                SecureStorage.Default.Remove(UserNameKey);
            }
            catch (Exception)
            {
                // nothing stored, or storage unavailable: either way we're signed out
            }

            if (wasSignedIn)
                SignInChanged?.Invoke(this, EventArgs.Empty);

            await Task.CompletedTask;
        }
    }
}
