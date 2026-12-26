using GritTrack.Api.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GritTrack.Api.Tests.Sql;

// finds out once whether this machine has SQL Server LocalDB (it ships with Visual Studio).
// the real SQL tests use it so they hit a true SQL Server without needing Docker or my .env password
public static class LocalDb
{
    private const string Server = @"(localdb)\MSSQLLocalDB";

    // no Windows? put a whole connection string in this variable and the same tests run
    // against that SQL Server instead (a throwaway container works great)
    private const string OtherServerVariable = "GRITTRACK_TEST_SQL";

    private static readonly string? OtherServer = Environment.GetEnvironmentVariable(OtherServerVariable);

    private static readonly Lazy<bool> IsAvailableLazy = new(Probe);

    /// <summary>True when LocalDB answered. Checked once, then remembered for the whole run.</summary>
    public static bool IsAvailable => IsAvailableLazy.Value;

    // windows login, no password anywhere. LocalDB only listens to the current Windows user anyway
    public static string ConnectionStringFor(string databaseName)
    {
        if (!string.IsNullOrWhiteSpace(OtherServer))
            return new SqlConnectionStringBuilder(OtherServer) { InitialCatalog = databaseName }.ConnectionString;

        return new SqlConnectionStringBuilder
        {
            DataSource = Server,
            InitialCatalog = databaseName,
            IntegratedSecurity = true,
            Encrypt = false,
            ConnectTimeout = 60
        }.ConnectionString;
    }

    /// <summary>Tries to open a connection to master. Not on Windows (and no other server set), or it fails = no LocalDB.</summary>
    private static bool Probe()
    {
        if (!OperatingSystem.IsWindows() && string.IsNullOrWhiteSpace(OtherServer))
            return false;

        try
        {
            using SqlConnection connection = new SqlConnection(ConnectionStringFor("master"));
            connection.Open();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}

// a [Fact] that skips itself (instead of failing) when LocalDB isn't on this machine
public sealed class LocalDbFactAttribute : FactAttribute
{
    /// <summary>Sets the skip reason when LocalDB is missing, so the test shows as skipped, not failed.</summary>
    public LocalDbFactAttribute()
    {
        if (!LocalDb.IsAvailable)
            Skip = "SQL Server LocalDB isn't available on this machine, so the real SQL Server test was skipped.";
    }
}

// one throwaway database per test class: migrated for real, then deleted when the tests finish
public sealed class LocalDbFixture : IDisposable
{
    /// <summary>A random name, so two test runs never share a database.</summary>
    public string DatabaseName { get; } = "GritTrackTests_" + Guid.NewGuid().ToString("N");

    /// <summary>Makes the database and runs the real migrations on it (only when LocalDB is there).</summary>
    public LocalDbFixture()
    {
        if (!LocalDb.IsAvailable)
            return;

        using GritTrackDbContext context = CreateContext();
        context.Database.Migrate();
    }

    // a fresh context each time, like one request in the real API
    public GritTrackDbContext CreateContext()
    {
        DbContextOptions<GritTrackDbContext> options = new DbContextOptionsBuilder<GritTrackDbContext>()
            .UseSqlServer(LocalDb.ConnectionStringFor(DatabaseName))
            .Options;

        return new GritTrackDbContext(options);
    }

    /// <summary>Deletes the throwaway database when the test class is done.</summary>
    public void Dispose()
    {
        if (!LocalDb.IsAvailable)
            return;

        using GritTrackDbContext context = CreateContext();
        context.Database.EnsureDeleted();
    }
}
