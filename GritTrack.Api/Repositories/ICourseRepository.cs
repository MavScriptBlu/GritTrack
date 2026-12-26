using GritTrack.Api.Models;

namespace GritTrack.Api.Repositories;

/// <summary>
/// Talks to wherever courses actually live. Part 1 this is a JSON file,
/// Part 2 swaps in SQL Server without anything above this interface changing.
/// Every call says whose courses it means. A null owner means the ones that belong to nobody.
/// </summary>
public interface ICourseRepository
{
    /// <summary>Every course this owner has.</summary>
    Task<List<Course>> GetAllAsync(Guid? ownerId, CancellationToken cancellationToken);

    /// <summary>One course by id, or null if it doesn't exist or it's somebody else's.</summary>
    Task<Course?> GetByIdAsync(Guid? ownerId, int id, CancellationToken cancellationToken);

    /// <summary>One of this owner's courses by its code (case-insensitive), or null if they don't have that code yet.</summary>
    Task<Course?> GetByCourseCodeAsync(Guid? ownerId, string courseCode, CancellationToken cancellationToken);

    /// <summary>Saves a brand new course and assigns it an id.</summary>
    Task<Course> AddAsync(Course course, CancellationToken cancellationToken);

    /// <summary>Overwrites an existing course. Returns false if that id doesn't exist for the course's owner.</summary>
    Task<bool> UpdateAsync(Course course, CancellationToken cancellationToken);

    /// <summary>Removes a course by id. Returns false if that id doesn't exist or it's somebody else's.</summary>
    Task<bool> DeleteAsync(Guid? ownerId, int id, CancellationToken cancellationToken);

    /// <summary>Gives every course that belongs to nobody to this account, and says how many that was.</summary>
    Task<int> ClaimUnownedAsync(Guid ownerId, CancellationToken cancellationToken);
}
