using GritTrack.Api.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace GritTrack.Api.Services;

/// <summary>Reads the account id out of the login token on this request.</summary>
public class CurrentAccount : ICurrentAccount
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly AuthOptions _options;

    /// <summary>Gets the current request and the auth settings handed in by the app.</summary>
    public CurrentAccount(IHttpContextAccessor httpContextAccessor, IOptions<AuthOptions> options)
    {
        _httpContextAccessor = httpContextAccessor;
        _options = options.Value;
    }

    /// <inheritdoc />
    public Guid? OwnerId
    {
        get
        {
            if (!_options.Enabled)
                return null;

            string? accountId = _httpContextAccessor.HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

            // login is on, so a request with no id should never get this far.
            // blow up instead of quietly treating it like the "no owner" pile
            return Guid.TryParse(accountId, out Guid ownerId)
                ? ownerId
                : throw new InvalidOperationException("Login is on but this request has no account id.");
        }
    }
}
