using GritTrack.Api.Data;
using GritTrack.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GritTrack.Api.Repositories;

/// <summary>Stores accounts in SQL Server through EF Core. Same promises as the JSON one, different home.</summary>
public class SqlAccountRepository : IAccountRepository
{
    private readonly GritTrackDbContext _context;

    /// <summary>Gets the DbContext for this request. Both are scoped, so they live and die together.</summary>
    public SqlAccountRepository(GritTrackDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => _context.Accounts.AsNoTracking().FirstOrDefaultAsync(account => account.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<Account?> GetByEmailAsync(string email, CancellationToken cancellationToken)
        => _context.Accounts.AsNoTracking().FirstOrDefaultAsync(account => account.Email == email, cancellationToken);

    /// <inheritdoc />
    public Task<bool> AnyAsync(CancellationToken cancellationToken)
        => _context.Accounts.AnyAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<bool> AddAsync(Account account, CancellationToken cancellationToken)
    {
        _context.Accounts.Add(account);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (SqlErrors.IsDuplicateKey(exception))
        {
            // let go of the one that didn't save, or the next save would try it again
            _context.Entry(account).State = EntityState.Detached;
            return false;
        }
    }
}
