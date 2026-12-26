// ============================================================================
// GritTrack API - backend for the GritTrack MAUI app
// connects mobile app to course/gpa data, handles auth, does the heavy lifting
// ============================================================================

using GritTrack.Api.Configuration;
using GritTrack.Api.Data;
using GritTrack.Api.Models;
using GritTrack.Api.Repositories;
using GritTrack.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;

// /* ---------- secrets first ---------- */

// grab SQL password from .env before anything else runs - it's gitignored so we're safe
DotEnvLoader.Load(Directory.GetCurrentDirectory());

// /* ---------- controllers and API docs ---------- */

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
{
    // validation errors use camelCase field names to match the JSON the client sent
    // otherwise the errors say "CourseCode" when the request sent "courseCode" - super annoying
    options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
});

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

// /* ---------- where courses and accounts live (JSON or SQL Server) ---------- */

// two options: JSON file for local dev, SQL Server for real deployments
// service layer doesn't care which one - it just sees ICourseRepository and IAccountRepository
string dataSource = builder.Configuration["DataSource"] ?? DataSources.Json;
switch (dataSource)
{
    case DataSources.Json:
        // singleton because everyone shares one file - scoped would be chaos
        builder.Services.AddSingleton<ICourseRepository, JsonCourseRepository>();
        builder.Services.AddSingleton<IAccountRepository, JsonAccountRepository>();
        break;

    case DataSources.SqlServer:
        // scoped on purpose: AddDbContext is scoped, so the repo using it has to be too.
        // a singleton here would trap one DbContext forever, and it can't handle two requests at once (docs/singleton-vs-scoped.md)
        builder.Services.AddDbContext<GritTrackDbContext>(options =>
            options.UseSqlServer(SqlConnectionStringFactory.Build(builder.Configuration)));
        builder.Services.AddScoped<ICourseRepository, SqlCourseRepository>();
        builder.Services.AddScoped<IAccountRepository, SqlAccountRepository>();
        break;

    default:
        throw new InvalidOperationException(
            $"DataSource '{dataSource}' is invalid. Use '{DataSources.Json}' or '{DataSources.SqlServer}'.");
}

// /* ---------- business layer ---------- */

builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IAccountService, AccountService>();

// who's asking. every course call uses this to stay inside one person's courses
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentAccount, CurrentAccount>();

// .NET's own password scrambler. more rounds than its default, so guessing stays slow
builder.Services.Configure<PasswordHasherOptions>(options => options.IterationCount = 210_000);
builder.Services.AddSingleton<IPasswordHasher<Account>, PasswordHasher<Account>>();

// /* ---------- login and auth ---------- */

// auth toggle: on = sign in, and you only see your own courses. off = no accounts (good for testing),
// and you only see the courses that belong to nobody, so turning it off never shows people's grades
AuthOptions authOptions = builder.Configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>() ?? new AuthOptions();

// no signing key on my own machine? make one up for this run, so a fresh clone just works.
// the catch: everybody has to sign in again after a restart. set a real one with task api:secrets
bool usesTemporarySigningKey = authOptions.Enabled
    && builder.Environment.IsDevelopment()
    && string.IsNullOrWhiteSpace(authOptions.SigningKey);
if (usesTemporarySigningKey)
{
    authOptions.SigningKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    builder.Configuration[$"{AuthOptions.SectionName}:{nameof(AuthOptions.SigningKey)}"] = authOptions.SigningKey;
}

builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection(AuthOptions.SectionName));
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();

if (authOptions.Enabled)
{
    // fail fast if the signing key is missing - better than cryptic errors on first login
    ValidateAuthSettings(authOptions);

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            // keep "sub" named "sub" instead of letting .NET swap in its long version
            options.MapInboundClaims = false;

            // a good signature isn't enough, the account has to still be here too.
            // catches old demo tokens, and tokens from before I switched between JSON and SQL Server
            options.Events = new JwtBearerEvents { OnTokenValidated = CheckAccountStillExistsAsync };

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = authOptions.Issuer,
                ValidateAudience = true,
                ValidAudience = authOptions.Audience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(authOptions.SigningKey!)),
                ClockSkew = TimeSpan.FromSeconds(30)
            };
        });

    builder.Services.AddAuthorizationBuilder()
        .AddPolicy(AuthPolicies.SignedIn, policy => policy.RequireAuthenticatedUser());
}
else
{
    // same policy name but auto-pass - controller code stays unchanged
    builder.Services.AddAuthorizationBuilder()
        .AddPolicy(AuthPolicies.SignedIn, policy => policy.RequireAssertion(_ => true));
}

// /* ---------- slow down password guessing ---------- */

// each address gets so many sign in and sign up tries a minute, then it's a 429 until the minute is up
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AuthPolicies.LoginAttempts, httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = authOptions.AttemptsPerMinute,
            Window = TimeSpan.FromMinutes(1)
        }));
});

// /* ---------- build the app ---------- */

WebApplication app = builder.Build();

// auto-migrate on startup - no manual EF commands needed
if (dataSource == DataSources.SqlServer)
    await ApplyMigrationsAsync(app);

// /* ---------- request pipeline ---------- */

// global exception handler - no try/catch spam in every action
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseRateLimiter();

// 401 when a protected route gets no token
if (authOptions.Enabled)
    app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// /* ---------- startup log and run ---------- */

// log what mode we're running in - helps debug "why did this fail" issues
app.Logger.LogInformation("Data source: {DataSource}", dataSource);
app.Logger.LogInformation("Auth: {AuthState}", authOptions.Enabled ? "ON" : "OFF");
if (usesTemporarySigningKey)
    app.Logger.LogWarning("No Auth:SigningKey set, so this run made its own. Everyone has to sign in again after a restart.");

app.Run();

// /* ---------- helper functions ---------- */

// fails loud if auth is on but there's no usable signing key
// use: dotnet user-secrets set "Auth:SigningKey" "something-long-and-random"
static void ValidateAuthSettings(AuthOptions authOptions)
{
    const int minimumSigningKeyLength = 32;
    if (!string.IsNullOrWhiteSpace(authOptions.SigningKey) && authOptions.SigningKey.Length >= minimumSigningKeyLength)
        return;

    throw new InvalidOperationException(
        $"Auth:Enabled is true but Auth:SigningKey is missing or shorter than {minimumSigningKeyLength} characters. " +
        "Set it with: dotnet user-secrets set \"Auth:SigningKey\" \"<long random text>\" " +
        "(run from the GritTrack.Api folder), or set Auth:Enabled to false.");
}

// turns the token away (401) when the account it was made for isn't here
static async Task CheckAccountStillExistsAsync(TokenValidatedContext context)
{
    IAccountRepository accounts = context.HttpContext.RequestServices.GetRequiredService<IAccountRepository>();
    string? accountId = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

    if (!Guid.TryParse(accountId, out Guid id) || await accounts.GetByIdAsync(id, context.HttpContext.RequestAborted) is null)
        context.Fail("This token's account doesn't exist.");
}

// applies EF migrations with retry - SQL Server containers lie about being ready
// (the retry rules live in DatabaseMigrationRunner so they can be tested)
static Task ApplyMigrationsAsync(WebApplication app)
    => DatabaseMigrationRunner.RunWithRetryAsync(async () =>
    {
        using IServiceScope scope = app.Services.CreateScope();
        GritTrackDbContext context = scope.ServiceProvider.GetRequiredService<GritTrackDbContext>();
        await context.Database.MigrateAsync();
    }, app.Logger);
