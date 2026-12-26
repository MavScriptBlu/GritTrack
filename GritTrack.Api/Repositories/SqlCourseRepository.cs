using GritTrack.Api.Data;
using GritTrack.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GritTrack.Api.Repositories;

/// <summary>Stores courses in SQL Server through EF Core. Same promises as the JSON repo, different home.</summary>
public class SqlCourseRepository : ICourseRepository
{
    private readonly GritTrackDbContext _context;

    /// <summary>Gets the DbContext for this request. Both are scoped, so they live and die together.</summary>
    public SqlCourseRepository(GritTrackDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<List<Course>> GetAllAsync(Guid? ownerId, CancellationToken cancellationToken)
        => _context.Courses.AsNoTracking()
            .Where(course => course.OwnerId == ownerId)
            .OrderBy(course => course.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<Course?> GetByIdAsync(Guid? ownerId, int id, CancellationToken cancellationToken)
        => _context.Courses.FirstOrDefaultAsync(course => course.Id == id && course.OwnerId == ownerId, cancellationToken);

    /// <inheritdoc />
    public Task<Course?> GetByCourseCodeAsync(Guid? ownerId, string courseCode, CancellationToken cancellationToken)
    {
        // the column compares without caring about upper or lower case, same as the JSON repo
        string trimmedCode = courseCode.Trim();
        return _context.Courses.FirstOrDefaultAsync(course => course.OwnerId == ownerId && course.CourseCode == trimmedCode, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Course> AddAsync(Course course, CancellationToken cancellationToken)
    {
        // SQL Server hands out the id when it saves
        _context.Courses.Add(course);
        await _context.SaveChangesAsync(cancellationToken);
        return course;
    }

    /// <inheritdoc />
    public async Task<bool> UpdateAsync(Course course, CancellationToken cancellationToken)
    {
        Course? stored = await _context.Courses.FirstOrDefaultAsync(existing => existing.Id == course.Id && existing.OwnerId == course.OwnerId, cancellationToken);
        if (stored is null)
            return false;

        // when the caller already edited the tracked row itself there is nothing to copy
        if (!ReferenceEquals(stored, course))
            _context.Entry(stored).CurrentValues.SetValues(course);

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(Guid? ownerId, int id, CancellationToken cancellationToken)
    {
        Course? stored = await _context.Courses.FirstOrDefaultAsync(course => course.Id == id && course.OwnerId == ownerId, cancellationToken);
        if (stored is null)
            return false;

        _context.Courses.Remove(stored);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public Task<int> ClaimUnownedAsync(Guid ownerId, CancellationToken cancellationToken)
        => _context.Courses
            .Where(course => course.OwnerId == null)
            .ExecuteUpdateAsync(update => update.SetProperty(course => course.OwnerId, ownerId), cancellationToken);
}
