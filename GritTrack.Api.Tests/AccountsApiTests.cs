using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GritTrack.Api.DTOs;
using GritTrack.Api.Models;

namespace GritTrack.Api.Tests;

// signing up, signing in, and the big one: nobody gets to see or touch anybody else's courses.
// all through the real controllers on an in-memory server
public class AccountsApiTests : IDisposable
{
    private const string OtherEmail = "friend@example.com";

    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public AccountsApiTests()
    {
        _client = _factory.CreateApiClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    // /* ---------- helpers ---------- */

    private static CourseRequestDto SampleCourse(string courseCode = "CS201") => new()
    {
        Name = "Data Structures",
        CourseCode = courseCode,
        Instructor = "Dr. Rivera",
        Credits = 3,
        CurrentGrade = "A-"
    };

    private static Course OldCourse(string courseCode) => new()
    {
        Name = "From before accounts",
        CourseCode = courseCode,
        Credits = 3,
        CurrentGrade = "B",
        GradePoints = 3.0,
        CreatedAt = DateTime.UtcNow
    };

    private Task<HttpResponseMessage> RegisterAsync(string email = ApiFactory.Email, string? password = null)
        => _client.PostAsJsonAsync("api/auth/register", new { email, password = password ?? ApiFactory.Password });

    private Task<HttpResponseMessage> LoginAsync(string email = ApiFactory.Email, string? password = null)
        => _client.PostAsJsonAsync("api/auth/login", new { email, password = password ?? ApiFactory.Password });

    // a client that's signed in as a brand new account
    private async Task<HttpClient> CreateSignedInClientAsync(string email)
    {
        HttpResponseMessage response = await RegisterAsync(email);
        response.EnsureSuccessStatusCode();
        LoginResponseDto? login = await response.Content.ReadFromJsonAsync<LoginResponseDto>();

        HttpClient client = _factory.CreateApiClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }

    private static async Task<CourseResponseDto> CreateCourseAsync(HttpClient client, string courseCode = "CS201")
    {
        HttpResponseMessage response = await client.PostAsJsonAsync("api/courses", SampleCourse(courseCode));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CourseResponseDto>())!;
    }

    private static async Task<List<CourseResponseDto>> GetCoursesAsync(HttpClient client)
        => (await client.GetFromJsonAsync<List<CourseResponseDto>>("api/courses"))!;

    // ---- signing up ----

    [Fact]
    public async Task Register_Returns201_AndTheTokenWorksRightAway()
    {
        HttpResponseMessage response = await RegisterAsync();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        LoginResponseDto? login = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotEqual(Guid.Empty, login!.AccountId);
        Assert.Equal(ApiFactory.Email, login.Email);
        Assert.True(login.ExpiresAtUtc > DateTime.UtcNow);

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        Assert.Empty(await GetCoursesAsync(_client));
    }

    [Fact]
    public async Task Register_NeverKeepsTheRealPassword()
    {
        await RegisterAsync();

        Account? account = await _factory.Accounts.GetByEmailAsync(ApiFactory.Email, CancellationToken.None);
        Assert.False(string.IsNullOrWhiteSpace(account!.PasswordHash));
        Assert.DoesNotContain(ApiFactory.Password, account.PasswordHash);
    }

    [Fact]
    public async Task Register_NeverSendsThePasswordOrItsHashBack()
    {
        HttpResponseMessage response = await RegisterAsync();

        string body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(ApiFactory.Password, body);
    }

    [Theory]
    [InlineData("blu@example.com")]
    [InlineData("BLU@Example.com")]
    [InlineData("  blu@example.com  ")]
    public async Task Register_WithAnEmailThatsTaken_Returns409(string sameEmail)
    {
        await RegisterAsync("blu@example.com");

        HttpResponseMessage response = await RegisterAsync(sameEmail, "a-different-password");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        // and the first person's password still works
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync()).StatusCode);
    }

    [Theory]
    [InlineData("", "long-enough-password", "email")]
    [InlineData("   ", "long-enough-password", "email")]
    [InlineData("not-an-email", "long-enough-password", "email")]
    [InlineData("blu@example.com", "", "password")]
    [InlineData("blu@example.com", "short12", "password")]
    public async Task Register_WithABadField_Returns400AndSaysWhichOne(string email, string password, string badField)
    {
        HttpResponseMessage response = await RegisterAsync(email, password);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains($"\"{badField}\"", await response.Content.ReadAsStringAsync());
        Assert.False(await _factory.Accounts.AnyAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Register_WithAGiantPassword_Returns400()
    {
        HttpResponseMessage response = await RegisterAsync(password: new string('x', 129));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---- signing in ----

    [Fact]
    public async Task Login_WithTheRightPassword_ReturnsATokenForTheSameAccount()
    {
        LoginResponseDto? registered = await (await RegisterAsync()).Content.ReadFromJsonAsync<LoginResponseDto>();

        HttpResponseMessage response = await LoginAsync(" BLU@example.com ");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        LoginResponseDto? login = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.Equal(registered!.AccountId, login!.AccountId);
        Assert.False(string.IsNullOrWhiteSpace(login.Token));
    }

    [Fact]
    public async Task Login_WrongPasswordAndUnknownEmail_LookExactlyTheSame()
    {
        await RegisterAsync();

        HttpResponseMessage wrongPassword = await LoginAsync(password: "not-the-password");
        HttpResponseMessage unknownEmail = await LoginAsync("nobody@example.com");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Contains("Email or password is wrong.", await wrongPassword.Content.ReadAsStringAsync());
        Assert.Contains("Email or password is wrong.", await unknownEmail.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_TheOldDemoUser_IsGone()
    {
        HttpResponseMessage response = await LoginAsync("demo");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithMissingFields_Returns400()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync("api/auth/login", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_TooManyTries_Returns429()
    {
        using ApiFactory factory = new ApiFactory(attemptsPerMinute: 3);
        using HttpClient client = factory.CreateApiClient();
        List<HttpStatusCode> answers = new List<HttpStatusCode>();

        for (int attempt = 0; attempt < 4; attempt++)
            answers.Add((await client.PostAsJsonAsync("api/auth/login", new { email = "blu@example.com", password = ApiFactory.Password })).StatusCode);

        Assert.Equal(
            new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests },
            answers);
    }

    [Fact]
    public async Task AToken_StopsWorking_WhenItsAccountIsGone()
    {
        using HttpClient client = await CreateSignedInClientAsync(ApiFactory.Email);
        _factory.Accounts.Clear();

        HttpResponseMessage response = await client.GetAsync("api/courses");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---- my courses are mine ----

    [Fact]
    public async Task GetAll_OnlyShowsMyOwnCourses()
    {
        using HttpClient mine = await CreateSignedInClientAsync(ApiFactory.Email);
        using HttpClient theirs = await CreateSignedInClientAsync(OtherEmail);
        await CreateCourseAsync(mine, "CS201");
        await CreateCourseAsync(theirs, "ART100");

        Assert.Equal("CS201", Assert.Single(await GetCoursesAsync(mine)).CourseCode);
        Assert.Equal("ART100", Assert.Single(await GetCoursesAsync(theirs)).CourseCode);
    }

    [Fact]
    public async Task SomebodyElsesCourse_IsA404_ForReadingEditingAndDeleting()
    {
        using HttpClient mine = await CreateSignedInClientAsync(ApiFactory.Email);
        using HttpClient theirs = await CreateSignedInClientAsync(OtherEmail);
        CourseResponseDto myCourse = await CreateCourseAsync(mine);
        string url = $"api/courses/{myCourse.Id}";

        // 404, not 403. a "you can't touch this" would confirm the course is there
        Assert.Equal(HttpStatusCode.NotFound, (await theirs.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await theirs.PutAsJsonAsync(url, SampleCourse("HACKED"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await theirs.DeleteAsync(url)).StatusCode);

        // and nothing about it changed
        Assert.Equal("CS201", Assert.Single(await GetCoursesAsync(mine)).CourseCode);
    }

    [Fact]
    public async Task TwoPeople_CanBothHaveTheSameClass()
    {
        using HttpClient mine = await CreateSignedInClientAsync(ApiFactory.Email);
        using HttpClient theirs = await CreateSignedInClientAsync(OtherEmail);

        await CreateCourseAsync(mine, "CS201");
        await CreateCourseAsync(theirs, "CS201");

        Assert.Single(await GetCoursesAsync(mine));
        Assert.Single(await GetCoursesAsync(theirs));
    }

    // ---- courses from before accounts existed ----

    [Fact]
    public async Task TheFirstAccount_GetsTheOldCourses_AndTheSecondGetsNone()
    {
        await _factory.Courses.AddAsync(OldCourse("OLD1"), CancellationToken.None);
        await _factory.Courses.AddAsync(OldCourse("OLD2"), CancellationToken.None);

        using HttpClient first = await CreateSignedInClientAsync(ApiFactory.Email);
        using HttpClient second = await CreateSignedInClientAsync(OtherEmail);

        Assert.Equal(new[] { "OLD1", "OLD2" }, (await GetCoursesAsync(first)).Select(course => course.CourseCode));
        Assert.Empty(await GetCoursesAsync(second));
    }

    // ---- login turned off ----

    [Fact]
    public async Task AuthOff_CoursesWorkWithNoToken_AndSignUpAndSignInAre404()
    {
        using ApiFactory factory = new ApiFactory(isAuthEnabled: false);
        using HttpClient client = factory.CreateApiClient();

        await CreateCourseAsync(client);
        Assert.Single(await GetCoursesAsync(client));

        object credentials = new { email = ApiFactory.Email, password = ApiFactory.Password };
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("api/auth/register", credentials)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("api/auth/login", credentials)).StatusCode);
    }

    [Fact]
    public async Task AuthOff_NeverShowsCoursesThatBelongToSomebody()
    {
        using ApiFactory factory = new ApiFactory(isAuthEnabled: false);
        using HttpClient client = factory.CreateApiClient();
        Course owned = OldCourse("SECRET");
        owned.OwnerId = Guid.NewGuid();
        await factory.Courses.AddAsync(owned, CancellationToken.None);

        Assert.Empty(await GetCoursesAsync(client));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"api/courses/{owned.Id}")).StatusCode);
    }
}
