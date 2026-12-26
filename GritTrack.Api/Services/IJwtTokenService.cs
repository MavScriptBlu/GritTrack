using GritTrack.Api.DTOs;
using GritTrack.Api.Models;

namespace GritTrack.Api.Services;

/// <summary>Hands out signed login tokens.</summary>
public interface IJwtTokenService
{
    /// <summary>Makes a signed token for the account, good for the configured number of minutes.</summary>
    LoginResponseDto CreateToken(Account account);
}
