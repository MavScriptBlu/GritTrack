using GritTrack.App.Tests.Support;
using GritTrack.Models;
using GritTrack.Services;

namespace GritTrack.App.Tests;

// the API can't store assignments yet, so the phone keeps them in local-assignments.json.
// these tests are about that file: do imports survive a restart, do duplicates stay out,
// and does a broken file ever take the app down
public class LocalAssignmentStoreTests : PhoneStaticsTestBase
{
    private static Assignment NewAssignment(string title, int dayOfMonth = 10, double points = 50) => new()
    {
        ID = Random.Shared.Next(1, 1_000_000),
        Title = title,
        DueDate = new DateTime(2026, 11, dayOfMonth, 9, 30, 0),
        PointsPossible = points,
        Type = AssignmentType.Homework,
        Notes = "from a test"
    };

    // ---- save and load ----

    [Fact]
    // adds and gets back assignments
    public async Task AddAsync_ThenGetAsync_GivesTheAssignmentsBack()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);

        AssignmentImportResult result = await store.AddAsync(7, new[] { NewAssignment("Lab 4"), NewAssignment("Midterm", 12, 100) });
        List<Assignment> loaded = await store.GetAsync(7);

        Assert.Equal(2, result.AddedCount);
        Assert.Equal(new[] { "Lab 4", "Midterm" }, loaded.Select(assignment => assignment.Title));
        Assert.Equal(100, loaded[1].PointsPossible);
        Assert.Equal(AssignmentType.Homework, loaded[0].Type);
    }

    [Fact]
    // writes JSON file
    public async Task AddAsync_WritesAJsonFileInTheAppDataFolder()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);

        await store.AddAsync(7, new[] { NewAssignment("Lab 4") });

        Assert.True(File.Exists(AssignmentFilePath));
        Assert.Contains("Lab 4", await File.ReadAllTextAsync(AssignmentFilePath));
    }

    [Fact]
    // file is created and is restart safe
    public async Task Assignments_SurviveARestart()
    {
        await new LocalAssignmentStore(AppDataFolder).AddAsync(7, new[] { NewAssignment("Lab 4") });

        // a brand new store object, like the app starting again tomorrow
        List<Assignment> afterRestart = await new LocalAssignmentStore(AppDataFolder).GetAsync(7);

        Assert.Equal("Lab 4", Assert.Single(afterRestart).Title);
    }

    [Fact]
    // puts course ID back
    public async Task GetAsync_PutsTheCourseIdBackOnEachAssignment()
    {
        // CourseID is left out of the JSON on purpose (the course already holds it), so the store has to restore it
        await new LocalAssignmentStore(AppDataFolder).AddAsync(7, new[] { NewAssignment("Lab 4") });

        List<Assignment> afterRestart = await new LocalAssignmentStore(AppDataFolder).GetAsync(7);

        Assert.Equal(7, Assert.Single(afterRestart).CourseID);
        Assert.DoesNotContain("CourseID", await File.ReadAllTextAsync(AssignmentFilePath));
    }

    [Fact]
    // empty course returns empty list
    public async Task GetAsync_ForACourseWithNothingSaved_IsAnEmptyList()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);

        Assert.Empty(await store.GetAsync(99));
    }

    [Fact]
    // separate per course
    public async Task Assignments_AreKeptSeparatePerCourse()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);
        await store.AddAsync(1, new[] { NewAssignment("Course one work") });
        await store.AddAsync(2, new[] { NewAssignment("Course two work") });

        Assert.Equal("Course one work", Assert.Single(await store.GetAsync(1)).Title);
        Assert.Equal("Course two work", Assert.Single(await store.GetAsync(2)).Title);
    }

    [Fact]
    // returns a copy of the list
    public async Task GetAsync_HandsBackACopyOfTheList_SoCallersCantScrambleTheStore()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);
        await store.AddAsync(7, new[] { NewAssignment("Lab 4") });

        List<Assignment> firstLook = await store.GetAsync(7);
        firstLook.Clear();

        Assert.Single(await store.GetAsync(7));
    }

    [Fact]
    // keeps earlier assignments
    public async Task AddAsync_KeepsEarlierAssignments_WhenMoreAreAddedLater()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);
        await store.AddAsync(7, new[] { NewAssignment("Lab 4") });

        await store.AddAsync(7, new[] { NewAssignment("Lab 5", 17) });

        Assert.Equal(new[] { "Lab 4", "Lab 5" }, (await new LocalAssignmentStore(AppDataFolder).GetAsync(7)).Select(assignment => assignment.Title));
    }

    // ---- duplicates ----

    [Fact]
    // skips duplicates
    public async Task AddAsync_SkipsAnAssignmentThatIsAlreadyThere()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);
        await store.AddAsync(7, new[] { NewAssignment("Lab 4") });

        AssignmentImportResult result = await store.AddAsync(7, new[] { NewAssignment("Lab 4"), NewAssignment("Lab 5", 17) });

        Assert.Equal(1, result.AddedCount);
        Assert.Equal(1, result.SkippedCount);
        Assert.Equal(2, (await store.GetAsync(7)).Count);
    }

    [Fact]
    // same title, different day
    public async Task AddAsync_SameTitleOnADifferentDay_IsANewAssignment()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);
        await store.AddAsync(7, new[] { NewAssignment("Weekly quiz", 10) });

        AssignmentImportResult result = await store.AddAsync(7, new[] { NewAssignment("Weekly quiz", 17) });

        Assert.Equal(1, result.AddedCount);
        Assert.Equal(0, result.SkippedCount);
    }

    [Fact]
    // same title, different course
    public async Task AddAsync_SameTitleInAnotherCourse_IsNotADuplicate()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);
        await store.AddAsync(1, new[] { NewAssignment("Final project") });

        AssignmentImportResult result = await store.AddAsync(2, new[] { NewAssignment("Final project") });

        Assert.Equal(1, result.AddedCount);
    }

    [Fact]
    // duplicates in one add
    public async Task AddAsync_DuplicatesInsideOnePasteAreSkippedToo()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);

        AssignmentImportResult result = await store.AddAsync(7, new[] { NewAssignment("Lab 4"), NewAssignment("Lab 4"), NewAssignment("Lab 4") });

        Assert.Equal(1, result.AddedCount);
        Assert.Equal(2, result.SkippedCount);
    }

    [Fact]
    // duplicates in one paste
    public async Task AddAsync_AllDuplicates_DoesNotRewriteTheFile()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);
        await store.AddAsync(7, new[] { NewAssignment("Lab 4") });
        DateTime writtenAt = File.GetLastWriteTimeUtc(AssignmentFilePath);
        File.SetLastWriteTimeUtc(AssignmentFilePath, writtenAt.AddHours(-1));
        DateTime marker = File.GetLastWriteTimeUtc(AssignmentFilePath);

        await store.AddAsync(7, new[] { NewAssignment("Lab 4") });

        Assert.Equal(marker, File.GetLastWriteTimeUtc(AssignmentFilePath));
    }

    [Fact]
    // nothing to add
    public async Task AddAsync_NothingToAdd_NeverCreatesTheFile()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);

        AssignmentImportResult result = await store.AddAsync(7, new[] { NewAssignment("   ") });

        Assert.Equal(0, result.AddedCount);
        Assert.Equal(1, result.SkippedCount);
        Assert.False(File.Exists(AssignmentFilePath));
    }

    // ---- deleting a course ----

    [Fact]
    // removing a course
    public async Task RemoveCourseAsync_ForgetsThatCoursesAssignments_AndKeepsTheRest()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);
        await store.AddAsync(1, new[] { NewAssignment("Keep me") });
        await store.AddAsync(2, new[] { NewAssignment("Delete me") });

        await store.RemoveCourseAsync(2);

        Assert.Empty(await new LocalAssignmentStore(AppDataFolder).GetAsync(2));
        Assert.Equal("Keep me", Assert.Single(await new LocalAssignmentStore(AppDataFolder).GetAsync(1)).Title);
    }

    [Fact]
    // removing non-existent course
    public async Task RemoveCourseAsync_ForACourseWithNothingSaved_DoesNothing()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);

        await store.RemoveCourseAsync(99);

        Assert.False(File.Exists(AssignmentFilePath));
    }

    // ---- a broken or missing file ----

    [Fact]
    // no file yet
    public async Task GetAsync_WithNoFileYet_IsEmpty_NotAnError()
    {
        Assert.False(File.Exists(AssignmentFilePath));

        Assert.Empty(await new LocalAssignmentStore(AppDataFolder).GetAsync(7));
    }

    [Theory]
    // messed up file tests
    [InlineData("this is not json")]
    [InlineData("{\"1\": [ {\"title\": ")]
    [InlineData("")]
    public async Task GetAsync_WithAMessedUpFile_StartsEmptyInsteadOfCrashing(string fileContents)
    {
        await File.WriteAllTextAsync(AssignmentFilePath, fileContents);

        Exception? exception = await Record.ExceptionAsync(async () => Assert.Empty(await new LocalAssignmentStore(AppDataFolder).GetAsync(7)));

        Assert.Null(exception);
    }

    [Fact]
    // after a messed up file
    public async Task AddAsync_AfterAMessedUpFile_WritesAGoodFileAgain()
    {
        await File.WriteAllTextAsync(AssignmentFilePath, "garbage");
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);

        await store.AddAsync(7, new[] { NewAssignment("Lab 4") });

        Assert.Equal("Lab 4", Assert.Single(await new LocalAssignmentStore(AppDataFolder).GetAsync(7)).Title);
    }

    [Fact]
    // many saves at once
    public async Task ManySavesAtOnce_AllMakeItIntoTheFile()
    {
        // two imports that land at the same moment must not eat each other's work
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);

        await Task.WhenAll(Enumerable.Range(1, 20).Select(number =>
            store.AddAsync(7, new[] { NewAssignment($"Assignment {number}", 1 + number) })));

        Assert.Equal(20, (await new LocalAssignmentStore(AppDataFolder).GetAsync(7)).Count);
    }

    // ---- final project: photos, reminders, and courses made offline ----

    [Fact]
    public async Task UpdateAsync_SavesThePhotoAndReminder_AndTheySurviveARestart()
    {
        Assignment assignment = NewAssignment("Lab 4");
        await new LocalAssignmentStore(AppDataFolder).AddAsync(7, new[] { assignment });

        assignment.PhotoFileName = "abc123.jpg";
        assignment.ReminderOn = true;
        assignment.IsCompleted = true;
        await new LocalAssignmentStore(AppDataFolder).UpdateAsync(7, assignment);

        // a brand new store reads the file again, like opening the app the next day
        Assignment loaded = Assert.Single(await new LocalAssignmentStore(AppDataFolder).GetAsync(7));
        Assert.Equal("abc123.jpg", loaded.PhotoFileName);
        Assert.True(loaded.ReminderOn);
        Assert.True(loaded.IsCompleted);
    }

    [Fact]
    public async Task UpdateAsync_ForAnAssignmentThatIsNotThere_ChangesNothing()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);
        await store.AddAsync(7, new[] { NewAssignment("Lab 4") });

        await store.UpdateAsync(7, NewAssignment("Ghost"));

        Assert.Equal("Lab 4", Assert.Single(await store.GetAsync(7)).Title);
    }

    [Fact]
    public async Task MoveCourseAsync_CarriesAssignmentsFromTheTemporaryIdToTheRealOne()
    {
        LocalAssignmentStore store = new LocalAssignmentStore(AppDataFolder);
        await store.AddAsync(-1, new[] { NewAssignment("Lab 4") }); // -1 = course made offline

        await store.MoveCourseAsync(-1, 42);

        Assert.Empty(await store.GetAsync(-1));
        Assert.Equal("Lab 4", Assert.Single(await store.GetAsync(42)).Title);
    }
}

// the duplicate rule on its own, with no file involved
public class AssignmentDuplicateRuleTests
{
    private static Assignment Make(string title, DateTime due) => new() { Title = title, DueDate = due };

    [Fact]
    // ignores caps and spaces and time of day
    public void KeyOf_IgnoresCapitalsAndSpaces_AndTheTimeOfDay()
    {
        (string TitleKey, DateTime DueDay) morning = AssignmentDuplicateRule.KeyOf(Make("  Lab 4  ", new DateTime(2026, 11, 5, 8, 0, 0)));
        (string TitleKey, DateTime DueDay) night = AssignmentDuplicateRule.KeyOf(Make("LAB 4", new DateTime(2026, 11, 5, 23, 59, 0)));

        Assert.Equal(morning, night);
    }

    [Fact]
    // different days matter
    public void KeyOf_DifferentDays_AreDifferent()
    {
        (string TitleKey, DateTime DueDay) first = AssignmentDuplicateRule.KeyOf(Make("Lab 4", new DateTime(2026, 11, 5)));
        (string TitleKey, DateTime DueDay) second = AssignmentDuplicateRule.KeyOf(Make("Lab 4", new DateTime(2026, 11, 6)));

        Assert.NotEqual(first, second);
    }

    [Fact]
    // keeps only new assignments
    public void Filter_KeepsOnlyTheNewOnes_AndCountsTheRest()
    {
        Assignment[] existing = new[] { Make("Lab 4", new DateTime(2026, 11, 5)) };
        Assignment[] incoming = new[]
        {
            Make("lab 4", new DateTime(2026, 11, 5, 17, 0, 0)),
            Make("Lab 5", new DateTime(2026, 11, 12)),
            Make("", new DateTime(2026, 11, 12))
        };

        AssignmentImportResult result = AssignmentDuplicateRule.Filter(existing, incoming);

        Assert.Equal(1, result.AddedCount);
        Assert.Equal(2, result.SkippedCount);
        Assert.Equal("Lab 5", Assert.Single(result.AddedAssignments).Title);
    }

    [Fact]
    // no incoming assignments
    public void Filter_WithNothingIncoming_AddsNothing()
    {
        AssignmentImportResult result = AssignmentDuplicateRule.Filter(Array.Empty<Assignment>(), Array.Empty<Assignment>());

        Assert.Equal(0, result.AddedCount);
        Assert.Equal(0, result.SkippedCount);
        Assert.Empty(result.AddedAssignments);
    }
}
