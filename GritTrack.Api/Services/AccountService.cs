using GritTrack.Api.Models;
using GritTrack.Api.Repositories;
using Microsoft.AspNetCore.Identity;

namespace GritTrack.Api.Services;

/// <inheritdoc cref="IAccountService" />
public class AccountService : IAccountService
{
    // /* ---------- setup ---------- */

    private readonly IAccountRepository _accounts;
    private readonly ICourseRepository _courses;
    private readonly IPasswordHasher<Account> _passwordHasher;
    private readonly ILogger<AccountService> _logger;

    // a scrambled password that belongs to nobody. see CheckPasswordAsync for why
    private static string? _decoyHash;

    /// <summary>Gets the two repositories, .NET's password hasher and a logger handed in by the app.</summary>
    public AccountService(IAccountRepository accounts, ICourseRepository courses, IPasswordHasher<Account> passwordHasher, ILogger<AccountService> logger)
    {
        _accounts = accounts;
        _courses = courses;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    // /* ---------- signing up ---------- */

    /// <inheritdoc />
    public async Task<Account?> RegisterAsync(string email, string password, CancellationToken cancellationToken)
    {
        bool isFirstAccount = !await _accounts.AnyAsync(cancellationToken);

        Account account = new Account
        {
            Id = Guid.NewGuid(),
            Email = Normalize(email),
            CreatedAt = DateTime.UtcNow
        };
        account.PasswordHash = _passwordHasher.HashPassword(account, password);

        if (!await _accounts.AddAsync(account, cancellationToken))
            return null;

        // the id is fine to log. the email and password never are
        _logger.LogInformation("Account created: {AccountId}", account.Id);

        if (isFirstAccount)
        {
            // the account is saved now, so finish this even if the app hangs up on us
            int claimedCount = await _courses.ClaimUnownedAsync(account.Id, CancellationToken.None);
            _logger.LogInformation("First account, so it got the {CourseCount} courses from before accounts existed", claimedCount);
        }

        return account;
    }

    // /* ---------- signing in ---------- */

    /// <inheritdoc />
    public async Task<Account?> CheckPasswordAsync(string email, string password, CancellationToken cancellationToken)
    {
        Account? account = await _accounts.GetByEmailAsync(Normalize(email), cancellationToken);

        // no such account? check the password against a decoy anyway. skipping it would answer
        // faster, and that speed difference tells a stranger which emails have accounts
        PasswordVerificationResult result = _passwordHasher.VerifyHashedPassword(
            account ?? new Account(), account?.PasswordHash ?? GetDecoyHash(_passwordHasher), password);

        return result == PasswordVerificationResult.Failed ? null : account;
    }

    // /* ---------- helpers ---------- */

    /// <summary>The decoy, made once and kept. Hashing is slow on purpose, so making it every time would give it away.</summary>
    private static string GetDecoyHash(IPasswordHasher<Account> passwordHasher)
        => _decoyHash ??= passwordHasher.HashPassword(new Account(), Guid.NewGuid().ToString());

    /// <summary>One way to write every email, so capital letters never make a second account.</summary>
    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
