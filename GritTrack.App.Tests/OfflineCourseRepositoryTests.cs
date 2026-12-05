using GritTrack.Models;
using GritTrack.Services;
using GritTrack.Services.Offline;

namespace GritTrack.App.Tests;

// the whole offline flow against a fake server: go offline, make changes,
// come back, sync. uses real files in a throwaway folder
public class OfflineCourseRepositoryTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "grittrack-offline-" + Guid.NewGuid().ToString("N"));
    private readonly FakeCourseRepository _server = new();
    private readonly List<(int From, int To)> _idMoves = new();
    private readonly List<int> _discardedTemporaryIds = new();

    public OfflineCourseRepositoryTests()
    {
        Directory.CreateDirectory(_folder);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    // a fresh repository on the same files = "the app was closed and opened again"
    private OfflineCourseRepository NewRepository() => new(
        _server,
        new JsonFile<List<PendingChange>>(Path.Combine(_folder, "pending.json")),
        new JsonFile<List<Course>>(Path.Combine(_folder, "cache.json")),
        new GpaCalculatorService().GetGradePoints,
        (from, to) =>
        {
            _idMoves.Add((from, to));
            return Task.CompletedTask;
        },
        discardedId =>
        {
            _discardedTemporaryIds.Add(discardedId);
            return Task.CompletedTask;
        });

    private static Course NewCourse(string code, string grade = "A") => new()
    {
        Name = "Course " + code,
        CourseCode = code,
        Credits = 3,
        CurrentGrade = grade
    };

    [Fact]
    public async Task Online_SaveGoesStraightToTheServer()
    {
        OfflineCourseRepository repository = NewRepository();

        Course saved = await repository.SaveCourseAsync(NewCourse("CS101"));

        Assert.True(saved.ID > 0);
        Assert.False(saved.IsPendingSync);
        Assert.Equal(0, repository.PendingCount);
        Assert.Single(_server.Courses);
    }

    [Fact]
    public async Task Offline_SaveIsKeptOnThePhoneAndStillShowsInTheList()
    {
        OfflineCourseRepository repository = NewRepository();
        _server.IsDown = true;

        Course saved = await repository.SaveCourseAsync(NewCourse("CS101", grade: "B+"));
        List<Course> courses = await repository.GetCoursesAsync();

        Assert.True(saved.IsPendingSync);
        Assert.True(saved.ID < 0);
        Assert.Equal(3.3, saved.GradePoints); // worked out on the phone, no server to ask
        Assert.Equal(1, repository.PendingCount);
        Assert.True(repository.IsOffline);
        Assert.Equal("CS101", Assert.Single(courses).CourseCode);
        Assert.Empty(_server.Courses);
    }

    [Fact]
    public async Task Offline_ListComesFromTheSavedCopy()
    {
        OfflineCourseRepository repository = NewRepository();
        await repository.SaveCourseAsync(NewCourse("CS101"));
        await repository.GetCoursesAsync(); // online load saves the copy

        _server.IsDown = true;
        List<Course> courses = await NewRepository().GetCoursesAsync();

        Assert.Equal("CS101", Assert.Single(courses).CourseCode);
    }

    [Fact]
    public async Task WaitingChanges_SurviveClosingTheApp()
    {
        _server.IsDown = true;
        await NewRepository().SaveCourseAsync(NewCourse("CS101"));

        OfflineCourseRepository reopened = NewRepository();
        await reopened.GetCoursesAsync();

        Assert.Equal(1, reopened.PendingCount);
    }

    [Fact]
    public async Task Sync_SendsEverythingAndEmptiesTheList()
    {
        OfflineCourseRepository repository = NewRepository();
        Course existing = await repository.SaveCourseAsync(NewCourse("CS101"));

        _server.IsDown = true;
        Course offlineCourse = await repository.SaveCourseAsync(NewCourse("CS202"));
        existing.Name = "Renamed";
        await repository.SaveCourseAsync(existing);

        _server.IsDown = false;
        SyncResult result = await repository.SyncAsync();

        Assert.Equal(new SyncResult(SentCount: 2, ProblemCount: 0, StillWaitingCount: 0, StillOffline: false), result);
        Assert.Equal(0, repository.PendingCount);
        Assert.Equal(2, _server.Courses.Count);
        Assert.Contains(_server.Courses, course => course.Name == "Renamed");

        // the course made offline got a real ID, and the app was told so it can move its assignments
        int realId = _server.Courses.Single(course => course.CourseCode == "CS202").ID;
        Assert.Equal((offlineCourse.ID, realId), Assert.Single(_idMoves));
    }

    [Fact]
    public async Task Sync_WhileStillOffline_KeepsEverythingWaiting()
    {
        OfflineCourseRepository repository = NewRepository();
        _server.IsDown = true;
        await repository.SaveCourseAsync(NewCourse("CS101"));

        SyncResult result = await repository.SyncAsync();

        Assert.True(result.StillOffline);
        Assert.Equal(0, result.SentCount);
        Assert.Equal(1, repository.PendingCount);
    }

    [Fact]
    public async Task Sync_WhenTheServerSaysNo_KeepsThatChangeWithTheReason()
    {
        OfflineCourseRepository repository = NewRepository();
        _server.IsDown = true;
        await repository.SaveCourseAsync(NewCourse("DUPE"));
        await repository.SaveCourseAsync(NewCourse("FINE"));

        _server.IsDown = false;
        _server.RejectedCourseCode = "DUPE";
        SyncResult result = await repository.SyncAsync();

        Assert.Equal(1, result.SentCount);
        Assert.Equal(1, result.ProblemCount);
        Assert.Contains("already in use", Assert.Single(repository.Problems));

        // the user can throw the bad one away
        Assert.Equal(1, await repository.DiscardProblemsAsync());
        Assert.Equal(0, repository.PendingCount);
    }

    [Fact]
    public async Task Sync_RunTwice_NeverSendsTheSameChangeTwice()
    {
        OfflineCourseRepository repository = NewRepository();
        _server.IsDown = true;
        await repository.SaveCourseAsync(NewCourse("CS101"));
        _server.IsDown = false;

        await repository.SyncAsync();
        await repository.SyncAsync();

        Assert.Equal(new[] { "create CS101" }, _server.Calls);
    }

    [Fact]
    public async Task Offline_EditKeepsTheCoursesAssignments()
    {
        OfflineCourseRepository repository = NewRepository();
        Course saved = await repository.SaveCourseAsync(NewCourse("CS101"));
        _server.Assignments[saved.ID] = new List<Assignment> { new() { ID = 5, Title = "Lab 1" } };

        _server.IsDown = true;
        Course edited = await repository.SaveCourseAsync(new Course { ID = saved.ID, Name = "Renamed", CourseCode = "CS101", CurrentGrade = "A" });

        Assert.Equal("Lab 1", Assert.Single(edited.Assignments).Title);
    }

    [Fact]
    public async Task Offline_DeleteIsQueuedAndTheCourseLeavesTheList()
    {
        OfflineCourseRepository repository = NewRepository();
        Course saved = await repository.SaveCourseAsync(NewCourse("CS101"));
        await repository.GetCoursesAsync();

        _server.IsDown = true;
        await repository.DeleteCourseAsync(saved.ID);

        Assert.Empty(await repository.GetCoursesAsync());
        Assert.Single(_server.Courses); // still on the server until we sync

        _server.IsDown = false;
        await repository.SyncAsync();
        Assert.Empty(_server.Courses);
    }

    [Fact]
    public async Task Offline_DeletingACourseThatNeverSynced_ClearsItsTemporaryId()
    {
        // the next offline course reuses the same negative ID, so leftovers would land on it
        OfflineCourseRepository repository = NewRepository();
        _server.IsDown = true;
        Course offlineCourse = await repository.SaveCourseAsync(NewCourse("CS101"));

        await repository.DeleteCourseAsync(offlineCourse.ID);

        Assert.Equal(offlineCourse.ID, Assert.Single(_discardedTemporaryIds));
        Assert.Equal(0, repository.PendingCount);
    }

    [Fact]
    public async Task Sync_ThenRefreshFails_StillShowsTheEditThatWasJustSent()
    {
        OfflineCourseRepository repository = NewRepository();
        Course saved = await repository.SaveCourseAsync(NewCourse("CS101"));
        await repository.GetCoursesAsync();

        _server.IsDown = true;
        saved.Name = "Edited offline";
        await repository.SaveCourseAsync(saved);

        _server.IsDown = false;
        await repository.SyncAsync();

        // the server goes away again before the list can refresh, so the list comes from the saved copy
        _server.IsDown = true;
        List<Course> courses = await repository.GetCoursesAsync();

        Assert.Equal("Edited offline", Assert.Single(courses).Name);
    }

    [Fact]
    public async Task Sync_ThenRefreshFails_DoesNotBringBackACourseThatWasDeleted()
    {
        OfflineCourseRepository repository = NewRepository();
        Course saved = await repository.SaveCourseAsync(NewCourse("CS101"));
        await repository.GetCoursesAsync();

        _server.IsDown = true;
        await repository.DeleteCourseAsync(saved.ID);

        _server.IsDown = false;
        await repository.SyncAsync();

        _server.IsDown = true;
        Assert.Empty(await repository.GetCoursesAsync());
    }

    [Fact]
    public async Task Sync_WhenTheCourseIsAlreadyGoneOnTheServer_DropsTheChange()
    {
        OfflineCourseRepository repository = NewRepository();
        Course saved = await repository.SaveCourseAsync(NewCourse("CS101"));

        _server.IsDown = true;
        saved.Name = "Edited offline";
        await repository.SaveCourseAsync(saved);

        _server.IsDown = false;
        _server.Courses.Clear(); // someone else deleted it meanwhile
        SyncResult result = await repository.SyncAsync();

        Assert.Equal(0, result.ProblemCount);
        Assert.Equal(0, repository.PendingCount);
    }
}
