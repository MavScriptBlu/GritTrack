using GritTrack.Api.Models;
using GritTrack.Api.Repositories;

namespace GritTrack.Api.Tests;

// the real JSON file repo, pointed at a throwaway folder so the
// actual Data/courses.json never gets touched
public class JsonCourseRepositoryTests : IDisposable
{
    private readonly string _contentRoot = Path.Combine(Path.GetTempPath(), "grittrack-tests-" + Guid.NewGuid().ToString("N"));
    private readonly JsonCourseRepository _repository;

    public JsonCourseRepositoryTests()
    {
        Directory.CreateDirectory(_contentRoot);
        _repository = new JsonCourseRepository(new FakeEnvironment(_contentRoot));
    }

    public void Dispose() => Directory.Delete(_contentRoot, recursive: true);

    private string DataFile => Path.Combine(_contentRoot, "Data", "courses.json");

    private static Course NewCourse(string code) => new()
    {
        Name = "Data Structures",
        CourseCode = code,
        Credits = 3,
        CurrentGrade = "A",
        GradePoints = 4.0,
        CreatedAt = DateTime.UtcNow
    };

    [Fact]
    public async Task GetAll_WithNoFile_ReturnsEmptyList()
    {
        List<Course> courses = await _repository.GetAllAsync(null, CancellationToken.None);

        Assert.Empty(courses);
    }

    [Fact]
    public async Task GetAll_WithEmptyFile_ReturnsEmptyList()
    {
        await File.WriteAllTextAsync(DataFile, string.Empty);

        List<Course> courses = await _repository.GetAllAsync(null, CancellationToken.None);

        Assert.Empty(courses);
    }

    [Fact]
    public async Task Add_AssignsIdsAndWritesTheFile()
    {
        Course first = await _repository.AddAsync(NewCourse("CS201"), CancellationToken.None);
        Course second = await _repository.AddAsync(NewCourse("CS202"), CancellationToken.None);

        Assert.Equal(1, first.Id);
        Assert.Equal(2, second.Id);
        Assert.Contains("CS202", await File.ReadAllTextAsync(DataFile));

        // the temp file is only a stepping stone, it shouldn't hang around
        Assert.False(File.Exists(DataFile + ".tmp"));
    }

    [Fact]
    public async Task Add_FromManyCallersAtOnce_NeverHandsOutTheSameId()
    {
        IEnumerable<Task<Course>> adds = Enumerable.Range(0, 20)
            .Select(number => _repository.AddAsync(NewCourse($"CS{number}"), CancellationToken.None));

        Course[] saved = await Task.WhenAll(adds);

        Assert.Equal(20, saved.Select(course => course.Id).Distinct().Count());
        Assert.Equal(20, (await _repository.GetAllAsync(null, CancellationToken.None)).Count);
    }

    [Fact]
    public async Task UpdateAndDelete_OnMissingId_ReturnFalse()
    {
        Course ghost = NewCourse("CS999");
        ghost.Id = 42;

        Assert.False(await _repository.UpdateAsync(ghost, CancellationToken.None));
        Assert.False(await _repository.DeleteAsync(null, 42, CancellationToken.None));
    }

    [Fact]
    public async Task EachOwner_OnlyGetsTheirOwn()
    {
        Guid me = Guid.NewGuid();
        Course mine = NewCourse("CS201");
        mine.OwnerId = me;
        await _repository.AddAsync(mine, CancellationToken.None);
        await _repository.AddAsync(NewCourse("CS201"), CancellationToken.None);

        Assert.Equal(mine.Id, Assert.Single(await _repository.GetAllAsync(me, CancellationToken.None)).Id);
        Assert.Single(await _repository.GetAllAsync(null, CancellationToken.None));
        Assert.Null(await _repository.GetByIdAsync(Guid.NewGuid(), mine.Id, CancellationToken.None));
        Assert.Null(await _repository.GetByCourseCodeAsync(Guid.NewGuid(), "CS201", CancellationToken.None));
        Assert.False(await _repository.DeleteAsync(Guid.NewGuid(), mine.Id, CancellationToken.None));
    }

    [Fact]
    public async Task ClaimUnowned_PicksUpAFileFromBeforeAccountsExisted()
    {
        // what courses.json looks like today: no OwnerId anywhere in it
        await File.WriteAllTextAsync(DataFile, """[{"Id":5,"Name":"Old","CourseCode":"OLD1","Credits":3,"CurrentGrade":"A","GradePoints":4}]""");
        Guid me = Guid.NewGuid();

        Assert.Equal(1, await _repository.ClaimUnownedAsync(me, CancellationToken.None));
        Assert.Equal(0, await _repository.ClaimUnownedAsync(Guid.NewGuid(), CancellationToken.None));

        Assert.Equal(5, Assert.Single(await _repository.GetAllAsync(me, CancellationToken.None)).Id);
        Assert.Empty(await _repository.GetAllAsync(null, CancellationToken.None));
    }
}
