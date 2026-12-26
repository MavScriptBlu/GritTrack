using System.Net;
using System.Text;
using GritTrack.Services;
using GritTrack.Services.Api;
using Microsoft.Maui.Storage;

namespace GritTrack.App.Tests.Support;

// the pretend phone: a secure storage that lives in a dictionary and can be told to break
public sealed class FakeSecureStorage : ISecureStorage
{
    /// <summary>Everything "saved" to the pretend phone. Tests read this to see what got stored.</summary>
    public Dictionary<string, string> Values { get; } = new();

    /// <summary>Flip on to make reads blow up, like a locked phone.</summary>
    public bool ThrowOnRead { get; set; }

    /// <summary>Flip on to make saves blow up.</summary>
    public bool ThrowOnWrite { get; set; }

    /// <summary>Flip on to make deletes blow up.</summary>
    public bool ThrowOnRemove { get; set; }

    /// <summary>Hands back the saved value, or null if there isn't one.</summary>
    public Task<string?> GetAsync(string key)
    {
        if (ThrowOnRead)
            throw new InvalidOperationException("secure storage is locked");

        return Task.FromResult(Values.TryGetValue(key, out string? value) ? value : null);
    }

    /// <summary>Saves the value in the dictionary.</summary>
    public Task SetAsync(string key, string value)
    {
        if (ThrowOnWrite)
            throw new InvalidOperationException("secure storage is full");

        Values[key] = value;
        return Task.CompletedTask;
    }

    /// <summary>Deletes the value. True if there was something to delete.</summary>
    public bool Remove(string key)
    {
        if (ThrowOnRemove)
            throw new InvalidOperationException("secure storage can't delete");

        return Values.Remove(key);
    }
}

// what the app sent over the wire, saved so a test can look at it afterwards
public sealed record RecordedRequest(HttpMethod Method, Uri? Uri, string? Authorization, string Body)
{
    /// <summary>Just the path, like /api/courses.</summary>
    public string Path => Uri?.AbsolutePath ?? string.Empty;

    /// <summary>The path plus any ?query on the end.</summary>
    public string PathAndQuery => Uri?.PathAndQuery ?? string.Empty;
}

// stands in for the API. hands back whatever the test wants and remembers every request
public sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

    /// <summary>Takes the function that decides what to answer for each request.</summary>
    public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        _responder = responder;
    }

    /// <summary>Every request the app sent, in order.</summary>
    public List<RecordedRequest> Requests { get; } = new();

    // always answer the same thing
    public static StubHttpMessageHandler Always(HttpStatusCode statusCode, string? json = null)
        => new(_ => JsonResponse(statusCode, json));

    // pretend the network is down
    public static StubHttpMessageHandler Throwing(Exception exception)
        => new(_ => throw exception);

    /// <summary>Builds a response with that status and, if given, a JSON body.</summary>
    public static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string? json = null)
    {
        HttpResponseMessage response = new HttpResponseMessage(statusCode);
        if (json is not null)
            response.Content = new StringContent(json, Encoding.UTF8, "application/json");
        return response;
    }

    /// <summary>Writes the request down, then answers it with the responder.</summary>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // read the body now, before anything disposes the request
        string body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add(new RecordedRequest(request.Method, request.RequestUri, request.Headers.Authorization?.ToString(), body));

        return _responder(request);
    }
}

// the API address the app would use. real code adds the path to it
public static class TestApi
{
    /// <summary>A client pointed at the test API address that goes through the given handler.</summary>
    public static HttpClient CreateClient(HttpMessageHandler handler) => new(handler, disposeHandler: false)
    {
        BaseAddress = new Uri("https://localhost:5227/")
    };
}

// IHttpClientFactory that always hands out a client wired to the stub, and remembers which name was asked for
public sealed class StubHttpClientFactory : IHttpClientFactory
{
    private readonly HttpMessageHandler _handler;

    /// <summary>Takes the stub every client should go through.</summary>
    public StubHttpClientFactory(HttpMessageHandler handler)
    {
        _handler = handler;
    }

    /// <summary>Every client name the app asked for, in order.</summary>
    public List<string> RequestedNames { get; } = new();

    /// <summary>Writes the name down and hands back a client wired to the stub.</summary>
    public HttpClient CreateClient(string name)
    {
        RequestedNames.Add(name);
        return TestApi.CreateClient(_handler);
    }
}

// the pretend Shell. remembers where the app tried to go, and can act like the login page when it gets there
public sealed class FakeNavigationService : INavigationService
{
    /// <summary>Every route the app tried to go to, in order.</summary>
    public List<string> Routes { get; } = new();

    // runs when the app navigates. a test uses it to play the part of the login page
    public Action<string>? WhenNavigated { get; set; }

    /// <summary>Writes the route down and runs WhenNavigated, if a test set one.</summary>
    public Task GoToAsync(string route, IDictionary<string, object>? parameters = null)
    {
        Routes.Add(route);
        WhenNavigated?.Invoke(route);
        return Task.CompletedTask;
    }

    /// <summary>Does nothing. No pop ups in tests.</summary>
    public Task ShowAlertAsync(string title, string message) => Task.CompletedTask;
}

// a pretend login a test can switch between accounts
public sealed class FakeAuthService : IAuthService
{
    /// <summary>The token to hand out. Null means signed out.</summary>
    public string? Token { get; set; }

    /// <summary>How many times something asked for the token.</summary>
    public int TokenRequestCount { get; private set; }

    /// <summary>Signed in whenever there's a token.</summary>
    public bool IsSignedIn => Token is not null;

    /// <summary>The email of the pretend person.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Which pretend account is signed in.</summary>
    public Guid? AccountId { get; set; }

    public event EventHandler? SignInChanged;

    // when set, signing in or up throws this instead
    public Exception? LoginError { get; set; }

    /// <summary>Every sign in and sign up that was tried, like "register blu@example.com".</summary>
    public List<string> Attempts { get; } = new();

    /// <summary>What CompleteLogin got told, or null if nobody called it.</summary>
    public bool? CompletedWith { get; private set; }

    /// <summary>Plays the part of this account signing in, event and all. Null signs out.</summary>
    public void SwitchTo(Guid? accountId)
    {
        AccountId = accountId;
        Token = accountId is null ? null : $"token for {accountId}";
        SignInChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Counts the ask and hands back Token.</summary>
    public Task<string?> GetTokenAsync()
    {
        TokenRequestCount++;
        return Task.FromResult(Token);
    }

    public Task SignInAsync(string email, string password) => TryLogin("sign in", email);
    public Task RegisterAsync(string email, string password) => TryLogin("register", email);

    private Task TryLogin(string kind, string email)
    {
        Attempts.Add($"{kind} {email}");
        return LoginError is null ? Task.CompletedTask : Task.FromException(LoginError);
    }

    public Task SignOutAsync()
    {
        // same as the real one: no event when nobody was signed in
        if (Token is not null)
            SwitchTo(null);

        return Task.CompletedTask;
    }

    public void CompleteLogin(bool signedIn) => CompletedWith = signedIn;

    // the rest do nothing on purpose
    public Task RestoreAsync() => Task.CompletedTask;
    public Task<bool> RequestLoginAsync() => Task.FromResult(false);
    public Task<T> RunWriteAsync<T>(Func<Task<T>> write) => write();
}

// every test that touches the phone-only statics (secure storage, the app data folder) starts from this.
// it gives each test a fresh fake storage and its own empty folder, and cleans up after
[Collection("MauiStatics")]
public abstract class PhoneStaticsTestBase : IDisposable
{
    /// <summary>Swaps in a fresh fake storage and a brand new empty app data folder.</summary>
    protected PhoneStaticsTestBase()
    {
        SecureStorageFake = new FakeSecureStorage();
        SecureStorage.Default = SecureStorageFake;

        AppDataFolder = Path.Combine(Path.GetTempPath(), "grittrack-app-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(AppDataFolder);
        FileSystem.AppDataDirectory = AppDataFolder;
    }

    /// <summary>The fake storage this test is using, so it can peek inside or make it break.</summary>
    protected FakeSecureStorage SecureStorageFake { get; }

    /// <summary>This test's own throwaway app data folder.</summary>
    protected string AppDataFolder { get; }

    /// <summary>Where the app keeps the phone-only assignments file.</summary>
    protected string AssignmentFilePath => Path.Combine(AppDataFolder, "local-assignments.json");

    /// <summary>Deletes the throwaway folder when the test is done.</summary>
    public void Dispose()
    {
        if (Directory.Exists(AppDataFolder))
            Directory.Delete(AppDataFolder, recursive: true);
    }
}
