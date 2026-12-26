using GritTrack.Api.Models;

namespace GritTrack.Api.Services;

/// <summary>Signing up and checking passwords.</summary>
public interface IAccountService
{
    /// <summary>
    /// Makes an account. Null means that email is already taken.
    /// The very first account also gets every course that was there before accounts existed.
    /// </summary>
    Task<Account?> RegisterAsync(string email, string password, CancellationToken cancellationToken);

    /// <summary>The account if the email and password match, otherwise null (it doesn't say which one was wrong).</summary>
    Task<Account?> CheckPasswordAsync(string email, string password, CancellationToken cancellationToken);
}
