using System.Net;
using GritTrack.App.Tests.Support;
using GritTrack.Services.Api;

namespace GritTrack.App.Tests;

// the handler stamps the login token on every request once you're signed in, reads too (Project 4 cleanup).
// signed out, everything still goes out with no header: reads are public, writes get a 401 and the app asks you to log in
public class BearerTokenHandlerTests
{
    // runs one request through the handler and returns what actually went out
    private static async Task<RecordedRequest> SendThroughHandler(FakeAuthService authService, HttpMethod method)
    {
        StubHttpMessageHandler inner = StubHttpMessageHandler.Always(HttpStatusCode.OK);
        BearerTokenHandler handler = new BearerTokenHandler(authService) { InnerHandler = inner };
        using HttpMessageInvoker invoker = new HttpMessageInvoker(handler);
        using HttpRequestMessage request = new HttpRequestMessage(method, "https://localhost:5227/api/courses");

        using HttpResponseMessage response = await invoker.SendAsync(request, CancellationToken.None);

        return Assert.Single(inner.Requests);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Writes_GetTheBearerToken(string methodName)
    {
        FakeAuthService authService = new FakeAuthService { Token = "my.login.token" };

        RecordedRequest sent = await SendThroughHandler(authService, new HttpMethod(methodName));

        Assert.Equal("Bearer my.login.token", sent.Authorization);
    }

    // ---- reads ----
    // these used to say reads never get the token. the handler changed on 2026-11-15 and these never caught up,
    // so they were the 4 red ones in GritTrack.App.Tests

    [Theory]
    [InlineData("GET")]
    [InlineData("HEAD")]
    public async Task Reads_GetTheBearerToken_WhenYouAreSignedIn(string methodName)
    {
        FakeAuthService authService = new FakeAuthService { Token = "my.login.token" };

        RecordedRequest sent = await SendThroughHandler(authService, new HttpMethod(methodName));

        Assert.Equal("Bearer my.login.token", sent.Authorization);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("HEAD")]
    public async Task Reads_StillGoOut_WithNoAuthorizationHeader_WhenYouAreSignedOut(string methodName)
    {
        // browsing is public, so signed out you can still see the course list
        FakeAuthService authService = new FakeAuthService { Token = null };

        RecordedRequest sent = await SendThroughHandler(authService, new HttpMethod(methodName));

        Assert.Null(sent.Authorization);
        Assert.Equal(1, authService.TokenRequestCount);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Writes_StillGoOut_WhenThereIsNoToken_SoTheServerCanAnswer401(string methodName)
    {
        FakeAuthService authService = new FakeAuthService { Token = null };

        RecordedRequest sent = await SendThroughHandler(authService, new HttpMethod(methodName));

        Assert.Null(sent.Authorization);
        Assert.Equal(1, authService.TokenRequestCount);
    }

    [Fact]
    public async Task TheTokenIsAskedForOncePerWrite_SoAFreshLoginIsPickedUpRightAway()
    {
        FakeAuthService authService = new FakeAuthService { Token = "first" };
        StubHttpMessageHandler inner = StubHttpMessageHandler.Always(HttpStatusCode.OK);
        BearerTokenHandler handler = new BearerTokenHandler(authService) { InnerHandler = inner };
        using HttpMessageInvoker invoker = new HttpMessageInvoker(handler);

        using (HttpRequestMessage first = new HttpRequestMessage(HttpMethod.Post, "https://localhost:5227/api/courses"))
            (await invoker.SendAsync(first, CancellationToken.None)).Dispose();

        authService.Token = "second";

        using (HttpRequestMessage second = new HttpRequestMessage(HttpMethod.Post, "https://localhost:5227/api/courses"))
            (await invoker.SendAsync(second, CancellationToken.None)).Dispose();

        Assert.Equal(new[] { "Bearer first", "Bearer second" }, inner.Requests.Select(sent => sent.Authorization));
    }

    [Fact]
    public async Task TheResponseFromTheInnerHandler_IsPassedBackUntouched()
    {
        FakeAuthService authService = new FakeAuthService { Token = "my.login.token" };
        BearerTokenHandler handler = new BearerTokenHandler(authService)
        {
            InnerHandler = StubHttpMessageHandler.Always(HttpStatusCode.Created, """{"id":7}""")
        };
        using HttpMessageInvoker invoker = new HttpMessageInvoker(handler);
        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "https://localhost:5227/api/courses");

        using HttpResponseMessage response = await invoker.SendAsync(request, CancellationToken.None);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("""{"id":7}""", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task TheBodyOfTheRequest_IsNotChanged()
    {
        FakeAuthService authService = new FakeAuthService { Token = "my.login.token" };
        StubHttpMessageHandler inner = StubHttpMessageHandler.Always(HttpStatusCode.OK);
        BearerTokenHandler handler = new BearerTokenHandler(authService) { InnerHandler = inner };
        using HttpMessageInvoker invoker = new HttpMessageInvoker(handler);
        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "https://localhost:5227/api/courses")
        {
            Content = new StringContent("""{"name":"Databases"}""")
        };

        (await invoker.SendAsync(request, CancellationToken.None)).Dispose();

        Assert.Equal("""{"name":"Databases"}""", Assert.Single(inner.Requests).Body);
    }
}
