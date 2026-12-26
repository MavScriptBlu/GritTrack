using System.Net;
using System.Text.Json;
using GritTrack.App.Tests.Support;
using GritTrack.Services;
using GritTrack.Services.Api;

namespace GritTrack.App.Tests;

// the whole sign in story: log in, remember it, come back tomorrow, sign out, and the
// "logged out in the middle of a save" flow that opens the login page and carries on
public class AuthServiceTests : PhoneStaticsTestBase
{
    // a token that is good for a long time, and one that already ran out
    private const string GoodLoginJson = """{"accountId":"7d0c3f0e-1f0b-4c55-9a57-2f3a5f1f6a11","email":"blu@example.com","token":"good.login.token","expiresAtUtc":"2999-01-01T00:00:00Z"}""";
    private const string ExpiredLoginJson = """{"accountId":"7d0c3f0e-1f0b-4c55-9a57-2f3a5f1f6a11","email":"blu@example.com","token":"old.login.token","expiresAtUtc":"2000-01-01T00:00:00Z"}""";

    private static readonly Guid AccountId = Guid.Parse("7d0c3f0e-1f0b-4c55-9a57-2f3a5f1f6a11");

    private readonly FakeNavigationService _navigation = new();

    private AuthService CreateAuthService(StubHttpMessageHandler handler) => new(new StubHttpClientFactory(handler), _navigation);

    private AuthService CreateSignedInAuthService()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK, GoodLoginJson));
        authService.SignInAsync("blu@example.com", "password").GetAwaiter().GetResult();
        return authService;
    }

    // ---- signing in ----

    [Fact]
    public async Task SignInAsync_MarksMeSignedIn_AndRemembersWho()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK, GoodLoginJson));

        await authService.SignInAsync("  blu@example.com  ", "password");

        Assert.True(authService.IsSignedIn);
        Assert.Equal("blu@example.com", authService.Email);
        Assert.Equal(AccountId, authService.AccountId);
        Assert.Equal("good.login.token", await authService.GetTokenAsync());
    }

    [Fact]
    public async Task SignInAsync_TellsTheScreensExactlyOnce()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK, GoodLoginJson));
        int raisedCount = 0;
        authService.SignInChanged += (_, _) => raisedCount++;

        await authService.SignInAsync("blu@example.com", "password");

        Assert.Equal(1, raisedCount);
    }

    [Fact]
    public async Task SignInAsync_PostsTheEmailAndPasswordAsJson_ToTheLoginRoute_UsingTheLoginClient()
    {
        StubHttpMessageHandler handler = StubHttpMessageHandler.Always(HttpStatusCode.OK, GoodLoginJson);
        StubHttpClientFactory factory = new StubHttpClientFactory(handler);
        AuthService authService = new AuthService(factory, _navigation);

        await authService.SignInAsync("blu@example.com", "my-password");

        RecordedRequest sent = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal("/api/auth/login", sent.Path);
        using JsonDocument body = JsonDocument.Parse(sent.Body);
        Assert.Equal("blu@example.com", body.RootElement.GetProperty("email").GetString());
        Assert.Equal("my-password", body.RootElement.GetProperty("password").GetString());
        // the login client has no bearer handler, because login is where the token comes from in the first place
        Assert.Equal(AuthService.HttpClientName, Assert.Single(factory.RequestedNames));
        Assert.Null(sent.Authorization);
    }

    [Fact]
    public async Task SignInAsync_SavesTheTokenInSecureStorage_ButNeverThePassword()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK, GoodLoginJson));

        await authService.SignInAsync("blu@example.com", "my-super-secret-password");

        Assert.Equal(4, SecureStorageFake.Values.Count);
        Assert.Contains("good.login.token", SecureStorageFake.Values.Values);
        Assert.Contains("blu@example.com", SecureStorageFake.Values.Values);
        Assert.DoesNotContain(SecureStorageFake.Values.Values, value => value.Contains("my-super-secret-password"));
    }

    [Fact]
    public async Task SignInAsync_WrongPassword_SaysSoInPlainWords()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.Unauthorized));
        int raisedCount = 0;
        authService.SignInChanged += (_, _) => raisedCount++;

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(() => authService.SignInAsync("blu@example.com", "wrong"));

        // a 401 from the LOGIN route means bad credentials, not "please log in", so it must not be an AuthenticationRequiredException
        Assert.Equal("Email or password is wrong.", exception.Message);
        Assert.False(authService.IsSignedIn);
        Assert.Equal(0, raisedCount);
        Assert.Empty(SecureStorageFake.Values);
    }

    [Fact]
    public async Task SignInAsync_AuthTurnedOffOnTheServer_404_IsAFriendlyRequestError()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.NotFound));

        ApiRequestException exception = await Assert.ThrowsAnyAsync<ApiRequestException>(() => authService.SignInAsync("blu@example.com", "password"));

        Assert.False(authService.IsSignedIn);
        Assert.NotEmpty(exception.Message);
    }

    [Fact]
    public async Task SignInAsync_ServerError_IsAFriendlyRequestError()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.InternalServerError));

        ApiRequestException exception = await Assert.ThrowsAsync<ApiRequestException>(() => authService.SignInAsync("blu@example.com", "password"));

        Assert.Contains("error 500", exception.Message);
        Assert.False(authService.IsSignedIn);
    }

    [Fact]
    public async Task SignInAsync_ServerNotRunning_IsAFriendlyRequestError()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Throwing(new HttpRequestException("refused")));

        ApiRequestException exception = await Assert.ThrowsAnyAsync<ApiRequestException>(() => authService.SignInAsync("blu@example.com", "password"));

        Assert.Contains("Couldn't reach the GritTrack server", exception.Message);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("""{"token":"","expiresAtUtc":"2999-01-01T00:00:00Z"}""")]
    [InlineData("""{"token":"   ","expiresAtUtc":"2999-01-01T00:00:00Z"}""")]
    [InlineData("""{"expiresAtUtc":"2999-01-01T00:00:00Z"}""")]
    [InlineData("""{"token":"no.account.id","expiresAtUtc":"2999-01-01T00:00:00Z"}""")]
    public async Task SignInAsync_AnAnswerWithNoToken_IsNotALogin(string json)
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK, json));

        ApiRequestException exception = await Assert.ThrowsAsync<ApiRequestException>(() => authService.SignInAsync("blu@example.com", "password"));

        Assert.Contains("not with a login", exception.Message);
        Assert.False(authService.IsSignedIn);
        Assert.Empty(SecureStorageFake.Values);
    }

    [Fact]
    public async Task SignInAsync_StillWorksForThisRun_WhenSecureStorageCantSave()
    {
        SecureStorageFake.ThrowOnWrite = true;
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK, GoodLoginJson));

        await authService.SignInAsync("blu@example.com", "password");

        Assert.True(authService.IsSignedIn);
        Assert.Equal("good.login.token", await authService.GetTokenAsync());
    }

    [Fact]
    public async Task SignInAsync_ATokenThatAlreadyExpired_CountsAsSignedOut()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK, ExpiredLoginJson));

        await authService.SignInAsync("blu@example.com", "password");

        Assert.False(authService.IsSignedIn);
        Assert.Null(await authService.GetTokenAsync());
    }

    [Fact]
    public async Task SignInAsync_ServerTimesInOtherZones_AreConvertedToUtc()
    {
        // 2999-01-01 10:00 at +05:00 is 05:00 UTC, still far in the future either way
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK,
            """{"accountId":"7d0c3f0e-1f0b-4c55-9a57-2f3a5f1f6a11","email":"blu@example.com","token":"zone.token","expiresAtUtc":"2999-01-01T10:00:00+05:00"}"""));

        await authService.SignInAsync("blu@example.com", "password");

        Assert.True(authService.IsSignedIn);
        Assert.Equal("2999-01-01T05:00:00.0000000Z", SecureStorageFake.Values["grittrack_token_expires"]);
    }

    [Fact]
    public async Task ATokenThatRunsOut_KeepsTheAccount_SoOfflineModeStillKnowsWhoseFilesToShow()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK, ExpiredLoginJson));

        await authService.SignInAsync("blu@example.com", "password");

        Assert.False(authService.IsSignedIn);
        Assert.Equal(AccountId, authService.AccountId);
    }

    // ---- making an account ----

    [Fact]
    public async Task RegisterAsync_PostsToTheRegisterRoute_AndSignsRightIn()
    {
        StubHttpMessageHandler handler = StubHttpMessageHandler.Always(HttpStatusCode.Created, GoodLoginJson);
        AuthService authService = CreateAuthService(handler);

        await authService.RegisterAsync(" blu@example.com ", "my-password");

        RecordedRequest sent = Assert.Single(handler.Requests);
        Assert.Equal("/api/auth/register", sent.Path);
        using JsonDocument body = JsonDocument.Parse(sent.Body);
        Assert.Equal("blu@example.com", body.RootElement.GetProperty("email").GetString());
        Assert.True(authService.IsSignedIn);
        Assert.DoesNotContain(SecureStorageFake.Values.Values, value => value.Contains("my-password"));
    }

    [Fact]
    public async Task RegisterAsync_EmailTaken_ShowsWhatTheServerSaid()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.Conflict,
            """{"title":"Email already used","detail":"There's already an account with that email."}"""));

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => authService.RegisterAsync("blu@example.com", "my-password"));

        Assert.Equal("There's already an account with that email.", exception.Message);
        Assert.False(authService.IsSignedIn);
    }

    [Fact]
    public async Task SignInAsync_TooManyTries_SaysToWait()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.TooManyRequests));

        ApiRequestException exception = await Assert.ThrowsAsync<ApiRequestException>(() => authService.SignInAsync("blu@example.com", "guess"));

        Assert.Contains("Wait a minute", exception.Message);
    }

    // ---- signing out ----

    [Fact]
    public async Task SignOutAsync_ForgetsEverything_AndTellsTheScreens()
    {
        AuthService authService = CreateSignedInAuthService();
        int raisedCount = 0;
        authService.SignInChanged += (_, _) => raisedCount++;

        await authService.SignOutAsync();

        Assert.False(authService.IsSignedIn);
        Assert.Equal(string.Empty, authService.Email);
        Assert.Null(authService.AccountId);
        Assert.Null(await authService.GetTokenAsync());
        Assert.Empty(SecureStorageFake.Values);
        Assert.Equal(1, raisedCount);
    }

    [Fact]
    public async Task SignOutAsync_WhenNobodyIsSignedIn_DoesNotFakeAnEvent()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK));
        int raisedCount = 0;
        authService.SignInChanged += (_, _) => raisedCount++;

        await authService.SignOutAsync();

        Assert.Equal(0, raisedCount);
    }

    [Fact]
    public async Task SignOutAsync_StillSignsOut_WhenSecureStorageCantDelete()
    {
        AuthService authService = CreateSignedInAuthService();
        SecureStorageFake.ThrowOnRemove = true;

        await authService.SignOutAsync();

        Assert.False(authService.IsSignedIn);
    }

    // ---- coming back later ----

    [Fact]
    public async Task RestoreAsync_PicksUpTheLoginFromLastTime()
    {
        SecureStorageFake.Values["grittrack_token"] = "saved.token";
        SecureStorageFake.Values["grittrack_token_expires"] = DateTime.UtcNow.AddHours(1).ToString("O");
        SecureStorageFake.Values["grittrack_user"] = "blu@example.com";
        SecureStorageFake.Values["grittrack_account"] = AccountId.ToString();
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK));
        int raisedCount = 0;
        authService.SignInChanged += (_, _) => raisedCount++;

        await authService.RestoreAsync();

        Assert.True(authService.IsSignedIn);
        Assert.Equal("blu@example.com", authService.Email);
        Assert.Equal("saved.token", await authService.GetTokenAsync());
        Assert.Equal(1, raisedCount);
    }

    [Fact]
    public async Task RestoreAsync_ThrowsAwayALoginThatRanOut()
    {
        SecureStorageFake.Values["grittrack_token"] = "stale.token";
        SecureStorageFake.Values["grittrack_token_expires"] = DateTime.UtcNow.AddHours(-1).ToString("O");
        SecureStorageFake.Values["grittrack_user"] = "blu@example.com";
        SecureStorageFake.Values["grittrack_account"] = AccountId.ToString();
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK));

        await authService.RestoreAsync();

        Assert.False(authService.IsSignedIn);
        Assert.Null(await authService.GetTokenAsync());
        Assert.Empty(SecureStorageFake.Values);
    }

    [Fact]
    public async Task RestoreAsync_ThrowsAwayALoginFromTheOldDemoUser()
    {
        // saved before accounts existed, so there's no account id with it
        SecureStorageFake.Values["grittrack_token"] = "demo.token";
        SecureStorageFake.Values["grittrack_token_expires"] = DateTime.UtcNow.AddHours(1).ToString("O");
        SecureStorageFake.Values["grittrack_user"] = "demo";
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK));

        await authService.RestoreAsync();

        Assert.False(authService.IsSignedIn);
        Assert.Empty(SecureStorageFake.Values);
    }

    [Fact]
    public async Task RestoreAsync_NothingSaved_JustMeansSignedOut()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK));

        await authService.RestoreAsync();

        Assert.False(authService.IsSignedIn);
    }

    [Fact]
    public async Task RestoreAsync_ADateThatCantBeRead_JustMeansSignedOut()
    {
        SecureStorageFake.Values["grittrack_token"] = "saved.token";
        SecureStorageFake.Values["grittrack_token_expires"] = "not a date";
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK));

        await authService.RestoreAsync();

        Assert.False(authService.IsSignedIn);
    }

    [Fact]
    public async Task RestoreAsync_ATokenWithNoDate_JustMeansSignedOut()
    {
        SecureStorageFake.Values["grittrack_token"] = "saved.token";
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK));

        await authService.RestoreAsync();

        Assert.False(authService.IsSignedIn);
    }

    [Fact]
    public async Task RestoreAsync_LockedSecureStorage_StartsSignedOutInsteadOfCrashing()
    {
        SecureStorageFake.ThrowOnRead = true;
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK));

        Exception exception = await Record.ExceptionAsync(() => authService.RestoreAsync());

        Assert.Null(exception);
        Assert.False(authService.IsSignedIn);
    }

    // ---- the login page handshake ----

    [Fact]
    public async Task RequestLoginAsync_OpensTheLoginPage_AndReturnsWhatItReports()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK));
        // pretend the person typed their password and signed in
        _navigation.WhenNavigated = _ => authService.CompleteLogin(true);

        bool signedIn = await authService.RequestLoginAsync();

        Assert.True(signedIn);
        Assert.Equal(new[] { Routes.Login }, _navigation.Routes);
    }

    [Fact]
    public async Task RequestLoginAsync_ReturnsFalse_WhenThePageIsBackedOutOf()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK));
        _navigation.WhenNavigated = _ => authService.CompleteLogin(false);

        Assert.False(await authService.RequestLoginAsync());
    }

    [Fact]
    public async Task RequestLoginAsync_ASecondRequest_CancelsTheOneStillWaiting()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK));

        // the first login page never reports back
        Task<bool> first = authService.RequestLoginAsync();
        Assert.False(first.IsCompleted);

        // the second one replaces it. the first must not hang forever
        _navigation.WhenNavigated = _ => authService.CompleteLogin(true);
        bool second = await authService.RequestLoginAsync();

        Assert.False(await first);
        Assert.True(second);
    }

    [Fact]
    public void CompleteLogin_WithNobodyWaiting_DoesNothing()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK));

        Exception exception = Record.Exception(() => authService.CompleteLogin(true));

        Assert.Null(exception);
    }

    // ---- RunWriteAsync: the save that gets logged out halfway ----

    [Fact]
    public async Task RunWriteAsync_PassesTheResultStraightThrough_WhenNothingGoesWrong()
    {
        AuthService authService = CreateSignedInAuthService();

        string result = await authService.RunWriteAsync(() => Task.FromResult("saved"));

        Assert.Equal("saved", result);
        Assert.Empty(_navigation.Routes);
        Assert.True(authService.IsSignedIn);
    }

    [Fact]
    public async Task RunWriteAsync_On401_ForgetsTheOldToken_OpensLogin_ThenRunsTheSameWriteAgain()
    {
        AuthService authService = CreateSignedInAuthService();
        _navigation.WhenNavigated = _ => authService.CompleteLogin(true);
        int attemptCount = 0;

        string result = await authService.RunWriteAsync(() =>
        {
            attemptCount++;
            if (attemptCount == 1)
                throw new AuthenticationRequiredException();
            return Task.FromResult("saved after login");
        });

        Assert.Equal("saved after login", result);
        Assert.Equal(2, attemptCount);
        Assert.Equal(new[] { Routes.Login }, _navigation.Routes);
        // the turned down token was thrown away (the fake login page didn't sign in again)
        Assert.False(authService.IsSignedIn);
    }

    [Fact]
    public async Task RunWriteAsync_WhenLoginIsCancelled_ThrowsLoginCancelled_AndDoesNotRunTheWriteAgain()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK));
        _navigation.WhenNavigated = _ => authService.CompleteLogin(false);
        int attemptCount = 0;

        await Assert.ThrowsAsync<LoginCancelledException>(() => authService.RunWriteAsync<string>(() =>
        {
            attemptCount++;
            throw new AuthenticationRequiredException();
        }));

        Assert.Equal(1, attemptCount);
    }

    [Fact]
    public async Task RunWriteAsync_IfTheServerStillSays401AfterLogin_TheErrorReachesTheCaller()
    {
        // one retry only. never an endless login loop
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK));
        _navigation.WhenNavigated = _ => authService.CompleteLogin(true);
        int attemptCount = 0;

        await Assert.ThrowsAsync<AuthenticationRequiredException>(() => authService.RunWriteAsync<string>(() =>
        {
            attemptCount++;
            throw new AuthenticationRequiredException();
        }));

        Assert.Equal(2, attemptCount);
        Assert.Single(_navigation.Routes);
    }

    [Fact]
    public async Task RunWriteAsync_OtherErrors_PassThroughWithoutOpeningLogin()
    {
        AuthService authService = CreateSignedInAuthService();

        await Assert.ThrowsAsync<ApiRequestException>(() =>
            authService.RunWriteAsync<string>(() => throw new ApiRequestException("server is down")));

        Assert.Empty(_navigation.Routes);
        Assert.True(authService.IsSignedIn);
    }

    [Fact]
    public async Task RunWriteAsync_TellsTheScreensWhenTheOldTokenIsThrownAway()
    {
        AuthService authService = CreateSignedInAuthService();
        _navigation.WhenNavigated = _ => authService.CompleteLogin(true);
        int raisedCount = 0;
        authService.SignInChanged += (_, _) => raisedCount++;
        int attemptCount = 0;

        await authService.RunWriteAsync(() =>
        {
            attemptCount++;
            if (attemptCount == 1)
                throw new AuthenticationRequiredException();
            return Task.FromResult(true);
        });

        // the top bar's "Sign out" button has to flip back to "Sign in"
        Assert.Equal(1, raisedCount);
    }

    [Fact]
    public async Task RunWriteAsync_ALate401_DoesntKickOutThePersonWhoJustSignedIn()
    {
        AuthService authService = CreateAuthService(StubHttpMessageHandler.Always(HttpStatusCode.OK, GoodLoginJson));

        // the write starts signed out, and by the time its 401 lands somebody is signed in
        await Assert.ThrowsAsync<LoginCancelledException>(() => authService.RunWriteAsync<bool>(async () =>
        {
            await authService.SignInAsync("blu@example.com", "password");
            throw new AuthenticationRequiredException();
        }));

        Assert.True(authService.IsSignedIn);
    }
}
