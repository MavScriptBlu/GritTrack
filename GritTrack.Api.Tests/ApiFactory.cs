using GritTrack.Api.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GritTrack.Api.Tests;

// boots the real API in memory: no ports, no certs, nothing leaves the process
internal class ApiFactory : WebApplicationFactory<Program>
{
    // a throwaway login that only exists inside the test run
    public const string Email = "blu@example.com";

    // made up fresh every run, so there's no password sitting in the repo
    public static readonly string Password = Guid.NewGuid().ToString();

    private readonly bool _isAuthEnabled;
    private readonly int _attemptsPerMinute;

    /// <summary>Boots with login on by default. A test can turn it off, or shrink the "how many tries a minute" limit.</summary>
    public ApiFactory(bool isAuthEnabled = true, int attemptsPerMinute = 1000)
    {
        _isAuthEnabled = isAuthEnabled;
        _attemptsPerMinute = attemptsPerMinute;
    }

    /// <summary>The pretend course storage, so a test can peek inside or put old courses in it.</summary>
    public InMemoryCourseRepository Courses { get; } = new();

    /// <summary>The pretend account storage.</summary>
    public InMemoryAccountRepository Accounts { get; } = new();

    /// <summary>Sets the test settings before the API boots: JSON data and a test-only key.</summary>
    static ApiFactory()
    {
        // env vars beat every other config source, so the test values always win
        Environment.SetEnvironmentVariable("DataSource", "Json");
        Environment.SetEnvironmentVariable("Auth__SigningKey", "test-only-signing-key-that-is-long-enough-123456");
    }

    /// <summary>Runs the API as "Testing" and swaps in the in-memory repo.</summary>
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // not "Development", so the dev machine's user-secrets never get loaded
        builder.UseEnvironment("Testing");

        // these two change from test to test, so they go to this one API instead of the whole run
        builder.UseSetting("Auth:Enabled", _isAuthEnabled.ToString());
        builder.UseSetting("Auth:AttemptsPerMinute", _attemptsPerMinute.ToString());

        builder.ConfigureServices(services =>
        {
            // swap the JSON-file repos for the in-memory ones
            services.RemoveAll<ICourseRepository>();
            services.RemoveAll<IAccountRepository>();
            services.AddSingleton<ICourseRepository>(Courses);
            services.AddSingleton<IAccountRepository>(Accounts);
        });
    }

    // https base address + no auto-redirect, so the https-redirect middleware leaves requests alone
    public HttpClient CreateApiClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });
}
