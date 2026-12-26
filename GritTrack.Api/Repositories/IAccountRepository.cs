using GritTrack.Api.Models;

namespace GritTrack.Api.Repositories;

/// <summary>Where accounts live. JSON file or SQL Server, same idea as ICourseRepository.</summary>
public interface IAccountRepository
{
    /// <summary>One account by its id, or null if it isn't here.</summary>
    Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>One account by email (already trimmed and lower case), or null if nobody signed up with it.</summary>
    Task<Account?> GetByEmailAsync(string email, CancellationToken cancellationToken);

    /// <summary>True once at least one person has signed up.</summary>
    Task<bool> AnyAsync(CancellationToken cancellationToken);

    /// <summary>Saves a new account. Returns false if that email is already taken, even if two sign ups land at the same moment.</summary>
    Task<bool> AddAsync(Account account, CancellationToken cancellationToken);
}
