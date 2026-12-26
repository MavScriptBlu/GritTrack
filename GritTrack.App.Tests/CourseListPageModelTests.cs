using GritTrack.App.Tests.Support;
using GritTrack.Models;
using GritTrack.PageModels;
using GritTrack.Services;
using GritTrack.Services.Api;
using GritTrack.Services.Offline;
using GritTrack.Services.Photos;
using GritTrack.Services.Reminders;

namespace GritTrack.App.Tests;

// the home screen has one big job when somebody signs out: forget them.
// no courses, no GPA, no half typed anything left for the next person
public class CourseListPageModelTests
{
    private readonly FakeAuthService _authService = new();
    private readonly SlowCourses _courses = new();
    private readonly InMemoryGpaProfileRepository _profiles;

    public CourseListPageModelTests()
    {
        _profiles = new InMemoryGpaProfileRepository(_authService);
    }

    private CourseListPageModel CreatePage() => new(
        new GpaCalculatorService(),
        new GpaSimulatorService(new GpaCalculatorService()),
        _courses,
        _profiles,
        new NoTheme(),
        new FakeNavigationService(),
        new CourseListPageModelServices(_authService, _courses, new NoPhotos(), new NoReminders()));

    private static List<Course> OneCourse(string courseCode) => new()
    {
        new Course { ID = 1, Name = "Test", CourseCode = courseCode, Credits = 3, CurrentGrade = "A", GradePoints = 4 }
    };

    [Fact]
    public void SignedOut_ShowsTheSignInCard_InsteadOfAnError()
    {
        _courses.Answer(new AuthenticationRequiredException());

        CourseListPageModel page = CreatePage();

        Assert.True(page.NeedsSignIn);
        Assert.False(page.HasError);
        Assert.False(page.IsBusy);
    }

    [Fact]
    public void SigningIn_LoadsMyCourses()
    {
        _courses.Answer(new AuthenticationRequiredException());
        CourseListPageModel page = CreatePage();
        _courses.Answer(OneCourse("CS-210"));

        _authService.SwitchTo(Guid.NewGuid());

        Assert.False(page.NeedsSignIn);
        Assert.Equal("CS-210", Assert.Single(page.FilteredCourses).CourseCode);
        Assert.Equal(4.0, page.CurrentGpa);
    }

    [Fact]
    public void SigningOut_LeavesNothingOnScreen()
    {
        _authService.SwitchTo(Guid.NewGuid());
        _courses.Answer(OneCourse("CS-210"));
        CourseListPageModel page = CreatePage();
        page.SearchQuery = "CS";
        page.StartingGpaInput = "3.6";
        page.SyncMessage = "CS-210 is saved on this device.";
        page.DeleteCourseCommand.Execute(page.Courses[0]);

        page.AuthCommand.Execute(null);

        Assert.True(page.NeedsSignIn);
        Assert.Empty(page.Courses);
        Assert.Empty(page.FilteredCourses);
        Assert.Equal(0, page.CurrentGpa);
        Assert.Empty(page.SearchQuery);
        Assert.Empty(page.StartingGpaInput);
        Assert.False(page.ShowSyncCard);
        Assert.False(page.IsConfirmingDelete);
        Assert.Null(page.PendingDeleteCourse);
    }

    [Fact]
    public void ASlowLoad_FromTheLastPerson_NeverLandsOnTheNextPersonsScreen()
    {
        _authService.SwitchTo(Guid.NewGuid());
        TaskCompletionSource<List<Course>> slowLoad = _courses.AnswerLater();
        CourseListPageModel page = CreatePage();

        _courses.Answer(OneCourse("THEIRS"));
        _authService.SwitchTo(Guid.NewGuid());
        slowLoad.SetResult(OneCourse("MINE"));

        Assert.Equal("THEIRS", Assert.Single(page.Courses).CourseCode);
    }

    [Fact]
    public void ALoginThatRanOut_SignsOutAllTheWay()
    {
        _authService.SwitchTo(Guid.NewGuid());
        _courses.Answer(new AuthenticationRequiredException());

        CourseListPageModel page = CreatePage();

        Assert.False(_authService.IsSignedIn);
        Assert.True(page.NeedsSignIn);
        Assert.Equal("Sign in", page.AuthButtonText);
    }

    [Fact]
    public void LoginTurnedOffOnTheServer_StillShowsTheList()
    {
        _courses.Answer(OneCourse("CS-210"));

        CourseListPageModel page = CreatePage();

        Assert.False(page.NeedsSignIn);
        Assert.Single(page.Courses);
    }

    // ---- stand ins ----

    // a course list that answers with whatever the test says, now or later
    private sealed class SlowCourses : ICourseRepository, ISyncService
    {
        private Task<List<Course>> _answer = Task.FromResult(new List<Course>());

        public void Answer(List<Course> courses) => _answer = Task.FromResult(courses);
        public void Answer(Exception exception) => _answer = Task.FromException<List<Course>>(exception);

        public TaskCompletionSource<List<Course>> AnswerLater()
        {
            TaskCompletionSource<List<Course>> source = new TaskCompletionSource<List<Course>>();
            _answer = source.Task;
            return source;
        }

        public Task<List<Course>> GetCoursesAsync() => _answer;
        public Task<Course> SaveCourseAsync(Course course) => Task.FromResult(course);
        public Task DeleteCourseAsync(int courseId) => Task.CompletedTask;
        public Task<List<Assignment>> GetAssignmentsLocalAsync(int courseId) => Task.FromResult(new List<Assignment>());
        public Task<AssignmentImportResult> SaveAssignmentsLocalAsync(int courseId, IEnumerable<Assignment> assignments) => throw new NotSupportedException();
        public Task UpdateAssignmentLocalAsync(int courseId, Assignment assignment) => Task.CompletedTask;

        public bool IsOffline => false;
        public int PendingCount => 0;
        public IReadOnlyList<string> Problems => Array.Empty<string>();
#pragma warning disable CS0067 // nothing here ever syncs, so nothing raises it
        public event EventHandler? Changed;
#pragma warning restore CS0067
        public Task<SyncResult> SyncAsync() => Task.FromResult(new SyncResult(0, 0, 0, false));
        public Task<int> DiscardProblemsAsync() => Task.FromResult(0);
    }

    private sealed class NoTheme : IThemeService
    {
        public void ApplyGpaStatusTheme(GpaStatus status) { }
    }

    private sealed class NoPhotos : IPhotoService
    {
        public Task<PhotoResult> TakePhotoAsync() => throw new NotSupportedException();
        public Task<PhotoResult> PickFromGalleryAsync() => throw new NotSupportedException();
        public string GetFullPath(string fileName) => fileName;
        public void Delete(string? fileName) { }
    }

    private sealed class NoReminders : IReminderService
    {
        public Task<ReminderResult> ScheduleAsync(Assignment assignment, string courseCode) => throw new NotSupportedException();
        public void Cancel(Assignment assignment) { }
    }
}
