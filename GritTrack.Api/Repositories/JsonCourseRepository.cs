using System.Text.Json;
using GritTrack.Api.Models;

namespace GritTrack.Api.Repositories;

/// <summary>
/// Stores courses in a JSON file (Data/courses.json). Good for local dev, not for production.
/// One lock around the file means two requests never read and write it at the same time.
/// </summary>
public class JsonCourseRepository : ICourseRepository
{
    // /* ---------- setup ---------- */

    private readonly string _filePath;
    private readonly SemaphoreSlim _fileLock = new(1, 1);

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    /// <summary>Points at Data/courses.json under the app folder and makes the Data folder if it's missing.</summary>
    public JsonCourseRepository(IWebHostEnvironment environment)
    {
        string dataFolder = Path.Combine(environment.ContentRootPath, "Data");
        Directory.CreateDirectory(dataFolder);
        _filePath = Path.Combine(dataFolder, "courses.json");
    }

    // /* ---------- reads ---------- */

    /// <inheritdoc />
    public async Task<List<Course>> GetAllAsync(Guid? ownerId, CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            List<Course> courses = await ReadAllAsync(cancellationToken);
            return courses.Where(course => course.OwnerId == ownerId).ToList();
        }
        finally
        {
            _fileLock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<Course?> GetByIdAsync(Guid? ownerId, int id, CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            List<Course> courses = await ReadAllAsync(cancellationToken);
            return courses.FirstOrDefault(course => course.Id == id && course.OwnerId == ownerId);
        }
        finally
        {
            _fileLock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<Course?> GetByCourseCodeAsync(Guid? ownerId, string courseCode, CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            List<Course> courses = await ReadAllAsync(cancellationToken);
            return courses.FirstOrDefault(course =>
                course.OwnerId == ownerId &&
                string.Equals(course.CourseCode, courseCode, StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            _fileLock.Release();
        }
    }

    // /* ---------- writes ---------- */

    /// <inheritdoc />
    public async Task<Course> AddAsync(Course course, CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            List<Course> courses = await ReadAllAsync(cancellationToken);
            course.Id = courses.Count == 0 ? 1 : courses.Max(existing => existing.Id) + 1;
            courses.Add(course);

            await WriteAllAsync(courses, cancellationToken);
            return course;
        }
        finally
        {
            _fileLock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<bool> UpdateAsync(Course course, CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            List<Course> courses = await ReadAllAsync(cancellationToken);
            int index = courses.FindIndex(existing => existing.Id == course.Id && existing.OwnerId == course.OwnerId);
            if (index < 0)
                return false;

            courses[index] = course;
            await WriteAllAsync(courses, cancellationToken);
            return true;
        }
        finally
        {
            _fileLock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(Guid? ownerId, int id, CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            List<Course> courses = await ReadAllAsync(cancellationToken);
            int removed = courses.RemoveAll(course => course.Id == id && course.OwnerId == ownerId);
            if (removed == 0)
                return false;

            await WriteAllAsync(courses, cancellationToken);
            return true;
        }
        finally
        {
            _fileLock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<int> ClaimUnownedAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            List<Course> courses = await ReadAllAsync(cancellationToken);
            List<Course> unowned = courses.Where(course => course.OwnerId is null).ToList();
            if (unowned.Count == 0)
                return 0;

            foreach (Course course in unowned)
                course.OwnerId = ownerId;

            await WriteAllAsync(courses, cancellationToken);
            return unowned.Count;
        }
        finally
        {
            _fileLock.Release();
        }
    }

    // /* ---------- file helpers ---------- */

    /// <summary>
    /// Reads the entire file. The caller must hold the lock.
    /// Missing, empty, or busted file = start fresh instead of blowing up the API.
    /// </summary>
    private async Task<List<Course>> ReadAllAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using FileStream stream = File.OpenRead(_filePath);
            if (stream.Length == 0)
                return new List<Course>();

            List<Course>? courses = await JsonSerializer.DeserializeAsync<List<Course>>(stream, SerializerOptions, cancellationToken);
            return courses ?? new List<Course>();
        }
        catch (FileNotFoundException)
        {
            // first run, or file got deleted between runs. no file = no courses
            return new List<Course>();
        }
        catch (DirectoryNotFoundException)
        {
            // Data folder vanished, same deal
            return new List<Course>();
        }
        catch (JsonException)
        {
            // file is garbage. move it aside (don't wipe it) so the next save doesn't eat the evidence
            // name matches Data/*.json so it stays gitignored
            File.Move(_filePath, Path.Combine(Path.GetDirectoryName(_filePath)!, "courses.corrupt.json"), overwrite: true);
            return new List<Course>();
        }
    }

    /// <summary>
    /// Safe write: write a temp file first, then swap it in, so there are no half-written files.
    /// CancellationToken.None on purpose: a cancelled request shouldn't leave a torn temp file behind.
    /// </summary>
    private async Task WriteAllAsync(List<Course> courses, CancellationToken cancellationToken)
    {
        string tempPath = _filePath + ".tmp";
        string json = JsonSerializer.Serialize(courses, SerializerOptions);
        await File.WriteAllTextAsync(tempPath, json, CancellationToken.None);

        File.Move(tempPath, _filePath, overwrite: true);
    }
}
