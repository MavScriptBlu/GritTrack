using GritTrack.Api.Models;
using GritTrack.Api.Repositories;

namespace GritTrack.Api.Tests;

// stand-in for the real account storage so tests never touch Data/accounts.json
public class InMemoryAccountRepository : IAccountRepository
{
    private readonly List<Account> _accounts = new();
    private readonly object _lock = new();

    public Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
            return Task.FromResult(_accounts.FirstOrDefault(account => account.Id == id));
    }

    public Task<Account?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        lock (_lock)
            return Task.FromResult(_accounts.FirstOrDefault(account => account.Email == email));
    }

    public Task<bool> AnyAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
            return Task.FromResult(_accounts.Count > 0);
    }

    public Task<bool> AddAsync(Account account, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            if (_accounts.Any(existing => existing.Email == account.Email))
                return Task.FromResult(false);

            _accounts.Add(account);
            return Task.FromResult(true);
        }
    }

    // plays the part of an account that got removed after its token was handed out
    public void Clear()
    {
        lock (_lock)
            _accounts.Clear();
    }
}
