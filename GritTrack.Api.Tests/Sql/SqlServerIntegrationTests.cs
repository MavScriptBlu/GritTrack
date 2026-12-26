using GritTrack.Api.Data;
using GritTrack.Api.Models;
using GritTrack.Api.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace GritTrack.Api.Tests.Sql;

// the real thing: a real SQL Server (LocalDB), the real migrations, the real SqlCourseRepository.
// skipped on machines without LocalDB. every test makes its own course codes so they never trip over each other
public class SqlServerIntegrationTests : IClassFixture<LocalDbFixture>
{
    private readonly LocalDbFixture _database;

    public SqlServerIntegrationTests(LocalDbFixture database)
    {
        _database = database;
    }

    // 9 characters, so it fits the 10 character CourseCode column
    private static string NewCourseCode() => "T" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

    private static Course NewCourse(string courseCode, string name = "Test Course") => new()
    {
        Name = name,
        CourseCode = courseCode,
        Instructor = "Staff",
        Credits = 3,
        CurrentGrade = "B+",
        GradePoints = 3.3,
        CreatedAt = DateTime.UtcNow
    };

    // ---- migrations against a real server ----

    [LocalDbFact]
    public async Task Migrate_CreatesTheCoursesTable_AndRecordsInitialCreate()
    {
        await using GritTrackDbContext context = _database.CreateContext();

        List<string> appliedMigrations = (await context.Database.GetAppliedMigrationsAsync()).ToList();
        List<string> pendingMigrations = (await context.Database.GetPendingMigrationsAsync()).ToList();

        Assert.Contains(appliedMigrations, name => name.EndsWith("_InitialCreate"));
        Assert.Empty(pendingMigrations);
        Assert.Equal(0, await context.Courses.CountAsync(course => course.Id < 0));
    }

    [LocalDbFact]
    public async Task Migrate_CanRunAgain_WithoutHarmOrDuplicates()
    {
        // startup runs the migration every single time the API boots, so a second run has to be a no-op
        await using GritTrackDbContext context = _database.CreateContext();

        await context.Database.MigrateAsync();
        await context.Database.MigrateAsync();

        IEnumerable<string> appliedMigrations = await context.Database.GetAppliedMigrationsAsync();
        Assert.Equal(appliedMigrations.Count(), appliedMigrations.Distinct().Count());
    }

    [LocalDbFact]
    public async Task StartupRunner_AppliesMigrationsToABrandNewDatabase()
    {
        // the same call Program.cs makes on startup, aimed at an empty database
        string scratchDatabaseName = "GritTrackTests_" + Guid.NewGuid().ToString("N");
        DbContextOptions<GritTrackDbContext> options = new DbContextOptionsBuilder<GritTrackDbContext>()
            .UseSqlServer(LocalDb.ConnectionStringFor(scratchDatabaseName))
            .Options;

        await using GritTrackDbContext context = new GritTrackDbContext(options);
        try
        {
            await DatabaseMigrationRunner.RunWithRetryAsync(
                () => context.Database.MigrateAsync(),
                Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance,
                wait: _ => Task.CompletedTask);

            Assert.Empty(await context.Database.GetPendingMigrationsAsync());
        }
        finally
        {
            await context.Database.EnsureDeletedAsync();
        }
    }

    [LocalDbFact]
    public async Task CourseCodeIndex_StopsTwoCoursesWithTheSameCode()
    {
        string courseCode = NewCourseCode();
        await using (GritTrackDbContext first = _database.CreateContext())
        {
            first.Courses.Add(NewCourse(courseCode));
            await first.SaveChangesAsync();
        }

        await using GritTrackDbContext second = _database.CreateContext();
        second.Courses.Add(NewCourse(courseCode));

        // SQL Server itself says no, not just the service layer
        DbUpdateException exception = await Assert.ThrowsAsync<DbUpdateException>(() => second.SaveChangesAsync());
        Assert.IsType<SqlException>(exception.InnerException);
    }

    [LocalDbFact]
    public async Task ColumnLimits_AreEnforcedByTheDatabase()
    {
        await using GritTrackDbContext context = _database.CreateContext();
        context.Courses.Add(NewCourse("TOO-LONG-CODE-1234"));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    // ---- SqlCourseRepository ----

    [LocalDbFact]
    public async Task AddAsync_GivesTheCourseAnIdFromSqlServer()
    {
        await using GritTrackDbContext context = _database.CreateContext();
        SqlCourseRepository repository = new SqlCourseRepository(context);

        Course saved = await repository.AddAsync(NewCourse(NewCourseCode()), CancellationToken.None);

        Assert.True(saved.Id > 0);
    }

    [LocalDbFact]
    public async Task AddAsync_IdsKeepGoingUp()
    {
        await using GritTrackDbContext context = _database.CreateContext();
        SqlCourseRepository repository = new SqlCourseRepository(context);

        Course first = await repository.AddAsync(NewCourse(NewCourseCode()), CancellationToken.None);
        Course second = await repository.AddAsync(NewCourse(NewCourseCode()), CancellationToken.None);

        Assert.True(second.Id > first.Id);
    }

    [LocalDbFact]
    public async Task GetByIdAsync_FindsASavedCourse_AndAllItsFields()
    {
        string courseCode = NewCourseCode();
        int savedId;
        await using (GritTrackDbContext writeContext = _database.CreateContext())
        {
            Course saved = await new SqlCourseRepository(writeContext).AddAsync(NewCourse(courseCode, "Databases"), CancellationToken.None);
            savedId = saved.Id;
        }

        await using GritTrackDbContext readContext = _database.CreateContext();
        Course? found = await new SqlCourseRepository(readContext).GetByIdAsync(null, savedId, CancellationToken.None);

        Assert.NotNull(found);
        Assert.Equal("Databases", found.Name);
        Assert.Equal(courseCode, found.CourseCode);
        Assert.Equal("Staff", found.Instructor);
        Assert.Equal(3, found.Credits);
        Assert.Equal("B+", found.CurrentGrade);
        Assert.Equal(3.3, found.GradePoints);
    }

    [LocalDbFact]
    public async Task GetByIdAsync_ReturnsNull_ForAnIdThatDoesNotExist()
    {
        await using GritTrackDbContext context = _database.CreateContext();

        Course? found = await new SqlCourseRepository(context).GetByIdAsync(null, int.MaxValue, CancellationToken.None);

        Assert.Null(found);
    }

    [LocalDbFact]
    public async Task GetByCourseCodeAsync_IgnoresCapitalLetters_BecauseOfTheColumnCollation()
    {
        string courseCode = NewCourseCode();
        await using (GritTrackDbContext writeContext = _database.CreateContext())
            await new SqlCourseRepository(writeContext).AddAsync(NewCourse(courseCode), CancellationToken.None);

        await using GritTrackDbContext readContext = _database.CreateContext();
        Course? found = await new SqlCourseRepository(readContext).GetByCourseCodeAsync(null, courseCode.ToLowerInvariant(), CancellationToken.None);

        Assert.NotNull(found);
        Assert.Equal(courseCode, found.CourseCode);
    }

    [LocalDbFact]
    public async Task GetByCourseCodeAsync_TrimsSpacesAroundTheCode()
    {
        string courseCode = NewCourseCode();
        await using (GritTrackDbContext writeContext = _database.CreateContext())
            await new SqlCourseRepository(writeContext).AddAsync(NewCourse(courseCode), CancellationToken.None);

        await using GritTrackDbContext readContext = _database.CreateContext();
        Course? found = await new SqlCourseRepository(readContext).GetByCourseCodeAsync(null, $"  {courseCode}  ", CancellationToken.None);

        Assert.NotNull(found);
    }

    [LocalDbFact]
    public async Task GetByCourseCodeAsync_ReturnsNull_WhenNobodyHasThatCode()
    {
        await using GritTrackDbContext context = _database.CreateContext();

        Course? found = await new SqlCourseRepository(context).GetByCourseCodeAsync(null, "NOPE-NOPE", CancellationToken.None);

        Assert.Null(found);
    }

    [LocalDbFact]
    public async Task GetAllAsync_ReturnsCoursesInIdOrder_AndDoesNotTrackThem()
    {
        string firstCode = NewCourseCode();
        string secondCode = NewCourseCode();
        await using (GritTrackDbContext writeContext = _database.CreateContext())
        {
            SqlCourseRepository repository = new SqlCourseRepository(writeContext);
            await repository.AddAsync(NewCourse(firstCode), CancellationToken.None);
            await repository.AddAsync(NewCourse(secondCode), CancellationToken.None);
        }

        await using GritTrackDbContext readContext = _database.CreateContext();
        List<Course> courses = await new SqlCourseRepository(readContext).GetAllAsync(null, CancellationToken.None);

        List<Course> ourCourses = courses.Where(course => course.CourseCode == firstCode || course.CourseCode == secondCode).ToList();
        Assert.Equal(new[] { firstCode, secondCode }, ourCourses.Select(course => course.CourseCode));
        Assert.Equal(courses.Select(course => course.Id).OrderBy(id => id), courses.Select(course => course.Id));
        Assert.Empty(readContext.ChangeTracker.Entries());
    }

    [LocalDbFact]
    public async Task UpdateAsync_SavesChangesMadeToAnotherCopyOfTheCourse()
    {
        string courseCode = NewCourseCode();
        int savedId;
        await using (GritTrackDbContext writeContext = _database.CreateContext())
        {
            Course saved = await new SqlCourseRepository(writeContext).AddAsync(NewCourse(courseCode), CancellationToken.None);
            savedId = saved.Id;
        }

        // a detached copy, like the one the service builds from a request
        Course edited = NewCourse(courseCode, "Renamed Course");
        edited.Id = savedId;
        edited.CurrentGrade = "A";
        edited.GradePoints = 4.0;

        await using (GritTrackDbContext updateContext = _database.CreateContext())
            Assert.True(await new SqlCourseRepository(updateContext).UpdateAsync(edited, CancellationToken.None));

        await using GritTrackDbContext readContext = _database.CreateContext();
        Course? found = await new SqlCourseRepository(readContext).GetByIdAsync(null, savedId, CancellationToken.None);
        Assert.Equal("Renamed Course", found!.Name);
        Assert.Equal("A", found.CurrentGrade);
        Assert.Equal(4.0, found.GradePoints);
    }

    [LocalDbFact]
    public async Task UpdateAsync_SavesChangesMadeToTheTrackedCourse()
    {
        // the service loads a course, edits it in place, then calls UpdateAsync with that same object
        await using GritTrackDbContext context = _database.CreateContext();
        SqlCourseRepository repository = new SqlCourseRepository(context);
        Course course = await repository.AddAsync(NewCourse(NewCourseCode()), CancellationToken.None);

        course.Name = "Edited In Place";
        Assert.True(await repository.UpdateAsync(course, CancellationToken.None));

        await using GritTrackDbContext readContext = _database.CreateContext();
        Course? found = await new SqlCourseRepository(readContext).GetByIdAsync(null, course.Id, CancellationToken.None);
        Assert.Equal("Edited In Place", found!.Name);
    }

    [LocalDbFact]
    public async Task UpdateAsync_ReturnsFalse_ForAnIdThatDoesNotExist()
    {
        await using GritTrackDbContext context = _database.CreateContext();
        Course ghost = NewCourse(NewCourseCode());
        ghost.Id = int.MaxValue;

        Assert.False(await new SqlCourseRepository(context).UpdateAsync(ghost, CancellationToken.None));
    }

    [LocalDbFact]
    public async Task DeleteAsync_RemovesTheCourse()
    {
        int savedId;
        await using (GritTrackDbContext writeContext = _database.CreateContext())
        {
            Course saved = await new SqlCourseRepository(writeContext).AddAsync(NewCourse(NewCourseCode()), CancellationToken.None);
            savedId = saved.Id;
        }

        await using (GritTrackDbContext deleteContext = _database.CreateContext())
            Assert.True(await new SqlCourseRepository(deleteContext).DeleteAsync(null, savedId, CancellationToken.None));

        await using GritTrackDbContext readContext = _database.CreateContext();
        Assert.Null(await new SqlCourseRepository(readContext).GetByIdAsync(null, savedId, CancellationToken.None));
    }

    [LocalDbFact]
    public async Task DeleteAsync_ReturnsFalse_ForAnIdThatDoesNotExist()
    {
        await using GritTrackDbContext context = _database.CreateContext();

        Assert.False(await new SqlCourseRepository(context).DeleteAsync(null, int.MaxValue, CancellationToken.None));
    }

    // ---- accounts ----

    private static Account NewAccount() => new()
    {
        Id = Guid.NewGuid(),
        Email = $"{Guid.NewGuid():N}@example.com",
        PasswordHash = "scrambled",
        CreatedAt = DateTime.UtcNow
    };

    [LocalDbFact]
    public async Task Accounts_SaveAndComeBack_AndTheSameEmailTwiceIsTurnedDown()
    {
        Account account = NewAccount();
        Account sameEmail = NewAccount();
        sameEmail.Email = account.Email;

        await using (GritTrackDbContext writeContext = _database.CreateContext())
        {
            SqlAccountRepository repository = new SqlAccountRepository(writeContext);
            Assert.True(await repository.AddAsync(account, CancellationToken.None));
            Assert.False(await repository.AddAsync(sameEmail, CancellationToken.None));
        }

        await using GritTrackDbContext readContext = _database.CreateContext();
        SqlAccountRepository reader = new SqlAccountRepository(readContext);
        Assert.True(await reader.AnyAsync(CancellationToken.None));
        Assert.Equal(account.Id, (await reader.GetByEmailAsync(account.Email, CancellationToken.None))!.Id);
        Assert.Equal("scrambled", (await reader.GetByIdAsync(account.Id, CancellationToken.None))!.PasswordHash);
    }

    [LocalDbFact]
    public async Task TwoOwners_CanShareACode_ButOnlySeeTheirOwnCourse()
    {
        Account first = NewAccount();
        Account second = NewAccount();
        string courseCode = NewCourseCode();
        Course firstCourse = NewCourse(courseCode);
        firstCourse.OwnerId = first.Id;
        Course secondCourse = NewCourse(courseCode);
        secondCourse.OwnerId = second.Id;

        await using (GritTrackDbContext writeContext = _database.CreateContext())
        {
            writeContext.Accounts.AddRange(first, second);
            writeContext.Courses.AddRange(firstCourse, secondCourse);
            await writeContext.SaveChangesAsync();
        }

        await using GritTrackDbContext context = _database.CreateContext();
        SqlCourseRepository repository = new SqlCourseRepository(context);
        Assert.Equal(firstCourse.Id, Assert.Single(await repository.GetAllAsync(first.Id, CancellationToken.None)).Id);
        Assert.Equal(secondCourse.Id, (await repository.GetByCourseCodeAsync(second.Id, courseCode, CancellationToken.None))!.Id);
        Assert.Null(await repository.GetByIdAsync(second.Id, firstCourse.Id, CancellationToken.None));
        Assert.False(await repository.DeleteAsync(second.Id, firstCourse.Id, CancellationToken.None));
    }

    [LocalDbFact]
    public async Task UpgradingAnOldDatabase_KeepsTheCourses_AndTheFirstAccountCanClaimThem()
    {
        // build the database the way it looked before accounts, put a course in it, then upgrade
        string databaseName = "GritTrackTests_" + Guid.NewGuid().ToString("N");
        DbContextOptions<GritTrackDbContext> options = new DbContextOptionsBuilder<GritTrackDbContext>()
            .UseSqlServer(LocalDb.ConnectionStringFor(databaseName))
            .Options;

        await using GritTrackDbContext context = new GritTrackDbContext(options);
        try
        {
            string firstMigration = context.Database.GetMigrations().First();
            await context.GetService<IMigrator>().MigrateAsync(firstMigration);
            await context.Database.ExecuteSqlRawAsync(
                "INSERT INTO Courses (Name, CourseCode, Credits, CurrentGrade, GradePoints, CreatedAt) VALUES ('Old class', 'OLD1', 3, 'A', 4, SYSUTCDATETIME())");

            await context.Database.MigrateAsync();

            Account account = NewAccount();
            Assert.True(await new SqlAccountRepository(context).AddAsync(account, CancellationToken.None));
            SqlCourseRepository repository = new SqlCourseRepository(context);
            Assert.Equal(1, await repository.ClaimUnownedAsync(account.Id, CancellationToken.None));
            Course claimed = Assert.Single(await repository.GetAllAsync(account.Id, CancellationToken.None));
            Assert.Equal("Old class", claimed.Name);
            Assert.Empty(await repository.GetAllAsync(null, CancellationToken.None));
        }
        finally
        {
            await context.Database.EnsureDeletedAsync();
        }
    }
}
