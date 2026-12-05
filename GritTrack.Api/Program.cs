// ============================================================================
// GritTrack API - backend for the GritTrack MAUI app
// connects mobile app to course/gpa data, handles auth, does the heavy lifting
// ============================================================================

using GritTrack.Api.Configuration;
using GritTrack.Api.Data;
using GritTrack.Api.Repositories;
using GritTrack.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

// /* ---------- secrets first ---------- */

// grab SQL password from .env before anything else runs - it's gitignored so we're safe
DotEnvLoader.Load(Directory.GetCurrentDirectory());

// /* ---------- controllers and API docs ---------- */

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
{
    // validation errors use camelCase field names to match the JSON the client sent
    // otherwise you get "CourseCode" errors when you sent "courseCode" - super annoying
    options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
});

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

// /* ---------- where courses live (JSON or SQL Server) ---------- */

// pick your poison: JSON file for local dev, SQL Server for real deployments
// service layer doesn't care which one - it just sees ICourseRepository
string dataSource = builder.Configuration["DataSource"] ?? DataSources.Json;
switch (dataSource)
{
    case DataSources.Json:
        // singleton because everyone shares one file - scoped would be chaos
        builder.Services.AddSingleton<ICourseRepository, JsonCourseRepository>();
        break;

    case DataSources.SqlServer:
        // scoped on purpose: AddDbContext is scoped, so the repo using it has to be too.
        // a singleton here would trap one DbContext forever, and it can't handle two requests at once (docs/singleton-vs-scoped.md)
        builder.Services.AddDbContext<GritTrackDbContext>(options =>
            options.UseSqlServer(SqlConnectionStringFactory.Build(builder.Configuration)));
        builder.Services.AddScoped<ICourseRepository, SqlCourseRepository>();
        break;

    default:
        throw new InvalidOperationException(
            $"DataSource '{dataSource}' is invalid. Use '{DataSources.Json}' or '{DataSources.SqlServer}'.");
}

// /* ---------- business layer ---------- */

builder.Services.AddScoped<ICourseService, CourseService>();

// /* ---------- login and auth ---------- */

// auth toggle: off = anyone can write (good for testing), on = need a token
// GETs are always public because grades aren't sensitive data (yet?)
builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection(AuthOptions.SectionName));
AuthOptions authOptions = builder.Configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>() ?? new AuthOptions();
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();

if (authOptions.Enabled)
{
    // fail fast if secrets are missing - better than cryptic errors on first login
    ValidateAuthSettings(authOptions);

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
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
        .AddPolicy(AuthPolicies.WriteAccess, policy => policy.RequireAuthenticatedUser());
}
else
{
    // same policy name but auto-pass - controller code stays unchanged
    builder.Services.AddAuthorizationBuilder()
        .AddPolicy(AuthPolicies.WriteAccess, policy => policy.RequireAssertion(_ => true));
}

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

// 401 if you're missing a token on protected routes
if (authOptions.Enabled)
    app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// /* ---------- startup log and run ---------- */

// log what mode we're running in - helps debug "why did this fail" issues
app.Logger.LogInformation("Data source: {DataSource}", dataSource);
app.Logger.LogInformation("Auth: {AuthState}", authOptions.Enabled ? "ON" : "OFF");

app.Run();

// /* ---------- helper functions ---------- */

// yells at you if auth is on but you forgot to set the secrets
// use: dotnet user-secrets set "Auth:SigningKey" "something-long-and-random"
static void ValidateAuthSettings(AuthOptions authOptions)
{
    const int minimumSigningKeyLength = 32;
    List<string> problems = new List<string>();

    if (string.IsNullOrWhiteSpace(authOptions.SigningKey) || authOptions.SigningKey.Length < minimumSigningKeyLength)
        problems.Add($"Auth:SigningKey is missing or shorter than {minimumSigningKeyLength} characters");
    if (string.IsNullOrWhiteSpace(authOptions.DemoPassword))
        problems.Add("Auth:DemoPassword is missing");

    if (problems.Count == 0)
        return;

    throw new InvalidOperationException(
        $"Auth:Enabled is true but {string.Join(" and ", problems)}. " +
        "Set them with: dotnet user-secrets set \"Auth:SigningKey\" \"<long random text>\" " +
        "and dotnet user-secrets set \"Auth:DemoPassword\" \"<your demo password>\" " +
        "(run from the GritTrack.Api folder), or set Auth:Enabled to false.");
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
