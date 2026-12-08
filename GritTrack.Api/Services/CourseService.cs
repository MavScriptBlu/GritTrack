using GritTrack.Api.DTOs;
using GritTrack.Api.Models;
using GritTrack.Api.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GritTrack.Api.Services;

/// <summary>
/// Business logic for courses lives here.
/// Grade calculations, the duplicate code check, the stuff controllers shouldn't do.
/// </summary>
public class CourseService : ICourseService
{
    // /* ---------- setup ---------- */

    private readonly ICourseRepository _repository;

    // same grade table the MAUI app uses - keep these in sync or GPA goes wonky
    private static readonly Dictionary<string, double> GradeTable = new(StringComparer.OrdinalIgnoreCase)
    {
        { "A", 4.0 }, { "A-", 3.7 },
        { "B+", 3.3 }, { "B", 3.0 }, { "B-", 2.7 },
        { "C+", 2.3 }, { "C", 2.0 }, { "C-", 1.7 },
        { "D+", 1.3 }, { "D", 1.0 }, { "D-", 0.7 },
        { "F", 0.0 }
    };

    private readonly ILogger<CourseService> _logger;

    /// <summary>Gets the repository (JSON or SQL, it doesn't care which) and a logger.</summary>
    public CourseService(ICourseRepository repository, ILogger<CourseService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    // /* ---------- reads ---------- */

    /// <summary>Gets all courses, optionally filtered by grade letter.</summary>
    public async Task<List<Course>> GetCoursesAsync(string? grade, CancellationToken cancellationToken)
    {
        List<Course> courses = await _repository.GetAllAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(grade))
        {
            courses = courses
                .Where(course => string.Equals(course.CurrentGrade, grade, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return courses;
    }

    /// <summary>Straightforward lookup by id.</summary>
    public Task<Course?> GetCourseByIdAsync(int id, CancellationToken cancellationToken)
        => _repository.GetByIdAsync(id, cancellationToken);

    // /* ---------- writes ---------- */

    /// <summary>Creates a course, but checks for a duplicate course code first.</summary>
    public async Task<(SaveCourseOutcome Outcome, Course? Course)> CreateCourseAsync(CourseRequestDto request, CancellationToken cancellationToken)
    {
        // no two courses can have the same code - that's our uniqueness rule
        // trim first, because " CS201 " gets saved as "CS201" and would sneak past the check
        Course? existing = await _repository.GetByCourseCodeAsync(request.CourseCode.Trim(), cancellationToken);
        if (existing is not null)
            return (SaveCourseOutcome.DuplicateCourseCode, null);

        Course course = new Course
        {
            Name = request.Name.Trim(),
            CourseCode = request.CourseCode.Trim(),
            Instructor = request.Instructor?.Trim(),
            Credits = request.Credits,
            CurrentGrade = request.CurrentGrade.Trim(),
            GradePoints = GetGradePoints(request.CurrentGrade),
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            Course saved = await _repository.AddAsync(course, cancellationToken);
            _logger.LogInformation("Course created: id {CourseId}, code {CourseCode}", saved.Id, ForLog(saved.CourseCode));
            return (SaveCourseOutcome.Created, saved);
        }
        catch (DbUpdateException exception) when (IsDuplicateKey(exception))
        {
            _logger.LogWarning("Duplicate course code race condition on create: {CourseCode}", ForLog(course.CourseCode));
            return (SaveCourseOutcome.DuplicateCourseCode, null);
        }
    }

    /// <summary>Updates a course. NotFound if it's gone, DuplicateCourseCode if the code would collide with another course.</summary>
    public async Task<(SaveCourseOutcome Outcome, Course? Course)> UpdateCourseAsync(int id, CourseRequestDto request, CancellationToken cancellationToken)
    {
        Course? existing = await _repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
            return (SaveCourseOutcome.NotFound, null);

        // a course can keep its own code, but can't take another course's
        Course? codeOwner = await _repository.GetByCourseCodeAsync(request.CourseCode.Trim(), cancellationToken);
        if (codeOwner is not null && codeOwner.Id != id)
            return (SaveCourseOutcome.DuplicateCourseCode, null);

        existing.Name = request.Name.Trim();
        existing.CourseCode = request.CourseCode.Trim();
        existing.Instructor = request.Instructor?.Trim();
        existing.Credits = request.Credits;
        existing.CurrentGrade = request.CurrentGrade.Trim();
        existing.GradePoints = GetGradePoints(request.CurrentGrade);

        try
        {
            await _repository.UpdateAsync(existing, cancellationToken);
            _logger.LogInformation("Course updated: id {CourseId}, code {CourseCode}", existing.Id, ForLog(existing.CourseCode));
            return (SaveCourseOutcome.Updated, existing);
        }
        catch (DbUpdateException exception) when (IsDuplicateKey(exception))
        {
            _logger.LogWarning("Duplicate course code race condition on update: {CourseCode}", ForLog(existing.CourseCode));
            return (SaveCourseOutcome.DuplicateCourseCode, null);
        }
    }

    /// <summary>Deletes a course. Grabs its info first so we can log what got deleted.</summary>
    public async Task<bool> DeleteCourseAsync(int id, CancellationToken cancellationToken)
    {
        Course? existing = await _repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
            return false;

        string code = existing.CourseCode;
        bool deleted = await _repository.DeleteAsync(id, cancellationToken);
        if (deleted)
            _logger.LogInformation("Course deleted: id {CourseId}, code {CourseCode}", id, ForLog(code));

        return deleted;
    }

    // /* ---------- helpers ---------- */

    /// <summary>
    /// SQL Server says 2601 (unique index) or 2627 (unique constraint) when two rows would share a course code.
    /// Any other save failure is NOT a duplicate, so it's left alone and comes out as a normal server error.
    /// </summary>
    private static bool IsDuplicateKey(DbUpdateException exception)
        => exception.InnerException is SqlException { Number: 2601 or 2627 };

    /// <summary>Cleans text before it goes in the log: strips hidden control characters so nobody can fake extra log lines.</summary>
    private static string ForLog(string text)
        => new(text.Where(character => !char.IsControl(character)).ToArray());

    /// <summary>Letter grade to GPA points. Unknown grades = 0 (harsh but fair).</summary>
    private static double GetGradePoints(string letterGrade)
        => GradeTable.TryGetValue(letterGrade.Trim(), out double points) ? points : 0.0;
}
