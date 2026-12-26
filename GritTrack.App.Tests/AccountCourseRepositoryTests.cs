using System.Net;
using GritTrack.App.Tests.Support;
using GritTrack.Models;
using GritTrack.Services;
using GritTrack.Services.Api;
using GritTrack.Services.Offline;

namespace GritTrack.App.Tests;

// the shared phone story: whoever is signed in only ever gets their own saved copy,
// waiting changes and assignments, even with the server down
public class AccountCourseRepositoryTests : PhoneStaticsTestBase
{
    private const string MyCoursesJson = """[{"id":1,"name":"Databases","courseCode":"CS-210","credits":4,"currentGrade":"D","gradePoints":1}]""";

    private readonly Guid _me = Guid.NewGuid();
    private readonly Guid _them = Guid.NewGuid();
    private readonly FakeAuthService _authService = new();
    private bool _isServerDown;

    // answers with my course for my token and an empty list for anybody else
    private AccountCourseRepository CreateRepository()
    {
        StubHttpMessageHandler server = new StubHttpMessageHandler(request =>
        {
            if (_isServerDown)
                throw new HttpRequestException("refused");

            string? token = request.Headers.Authorization?.Parameter;
            if (token is null)
                return StubHttpMessageHandler.JsonResponse(HttpStatusCode.Unauthorized);

            return StubHttpMessageHandler.JsonResponse(HttpStatusCode.OK, token.Contains(_me.ToString()) ? MyCoursesJson : "[]");
        });
        BearerTokenHandler bearer = new BearerTokenHandler(_authService) { InnerHandler = server };
        return new AccountCourseRepository(_authService, new StubHttpClientFactory(bearer), new GpaCalculatorService());
    }

    private static Course NewCourse(string courseCode) => new() { Name = "Test", CourseCode = courseCode, Credits = 3, CurrentGrade = "A" };

    [Fact]
    public async Task Offline_TheNextPerson_NeverSeesMySavedCopy()
    {
        AccountCourseRepository repository = CreateRepository();
        _authService.SwitchTo(_me);
        Assert.Single(await repository.GetCoursesAsync());

        _isServerDown = true;
        _authService.SwitchTo(_them);
        Assert.Empty(await repository.GetCoursesAsync());

        // and mine is still there when I come back
        _authService.SwitchTo(_me);
        Assert.Equal("CS-210", Assert.Single(await repository.GetCoursesAsync()).CourseCode);
    }

    [Fact]
    public async Task WaitingChanges_StayWithWhoeverMadeThem_EvenAfterARestart()
    {
        _isServerDown = true;
        AccountCourseRepository repository = CreateRepository();
        _authService.SwitchTo(_me);
        await repository.SaveCourseAsync(NewCourse("MINE"));
        Assert.Equal(1, repository.PendingCount);

        _authService.SwitchTo(_them);
        Assert.Equal(0, repository.PendingCount);
        Assert.Empty(await repository.GetCoursesAsync());

        // the app closes and opens again
        _authService.SwitchTo(_me);
        AccountCourseRepository afterRestart = CreateRepository();
        Assert.Equal("MINE", Assert.Single(await afterRestart.GetCoursesAsync()).CourseCode);
        Assert.Equal(1, afterRestart.PendingCount);
    }

    [Fact]
    public async Task Assignments_AreKeptPerAccount()
    {
        AccountCourseRepository repository = CreateRepository();
        _authService.SwitchTo(_me);
        await repository.SaveAssignmentsLocalAsync(1, new[] { new Assignment { Title = "Lab 4", DueDate = new DateTime(2026, 11, 10) } });

        _authService.SwitchTo(_them);
        Assert.Empty(await repository.GetAssignmentsLocalAsync(1));

        _authService.SwitchTo(_me);
        Assert.Equal("Lab 4", Assert.Single(await repository.GetAssignmentsLocalAsync(1)).Title);
    }

    [Fact]
    public async Task SignedOut_AsksForALogin_AndNeverSavesAChangeWithNoNameOnIt()
    {
        AccountCourseRepository repository = CreateRepository();
        await Assert.ThrowsAsync<AuthenticationRequiredException>(() => repository.GetCoursesAsync());
        await Assert.ThrowsAsync<AuthenticationRequiredException>(() => repository.SyncAsync());

        _isServerDown = true;
        await Assert.ThrowsAsync<ApiUnreachableException>(() => repository.SaveCourseAsync(NewCourse("LOST")));
        Assert.Equal(0, repository.PendingCount);
        Assert.False(repository.IsOffline);
    }

    [Fact]
    public async Task FilesFromBeforeAccounts_GoToTheFirstPersonWhoSignsIn_AndNobodyElse()
    {
        LocalAssignmentStore oldStore = new LocalAssignmentStore(AppDataFolder);
        await oldStore.AddAsync(1, new[] { new Assignment { Title = "Old lab", DueDate = new DateTime(2026, 11, 10) } });
        AccountCourseRepository repository = CreateRepository();

        _authService.SwitchTo(_me);
        Assert.Equal("Old lab", Assert.Single(await repository.GetAssignmentsLocalAsync(1)).Title);
        Assert.False(File.Exists(AssignmentFilePath));

        _authService.SwitchTo(_them);
        Assert.Empty(await repository.GetAssignmentsLocalAsync(1));
    }

    [Fact]
    public void SwitchingAccounts_TellsTheSyncCardToLookAgain()
    {
        AccountCourseRepository repository = CreateRepository();
        int raisedCount = 0;
        repository.Changed += (_, _) => raisedCount++;

        _authService.SwitchTo(_me);

        Assert.Equal(1, raisedCount);
    }

    [Fact]
    public async Task StartingGpa_IsKeptPerAccount()
    {
        InMemoryGpaProfileRepository profiles = new InMemoryGpaProfileRepository(_authService);
        _authService.SwitchTo(_me);
        await profiles.SaveProfileAsync(new GpaProfile { StartingGpa = 3.6, StartingCredits = 45 });

        _authService.SwitchTo(_them);
        Assert.Equal(0, (await profiles.GetProfileAsync()).StartingCredits);

        _authService.SwitchTo(_me);
        Assert.Equal(3.6, (await profiles.GetProfileAsync()).StartingGpa);
    }
}
