using System.Security.Claims;
using System.Text;
using GritTrack.Api.Configuration;
using GritTrack.Api.DTOs;
using GritTrack.Api.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace GritTrack.Api.Services;

/// <inheritdoc cref="IJwtTokenService" />
public class JwtTokenService : IJwtTokenService
{
    private readonly AuthOptions _options;

    /// <summary>Grabs the "Auth" settings so it knows the signing key and how long tokens last.</summary>
    public JwtTokenService(IOptions<AuthOptions> options)
    {
        _options = options.Value;
    }

    /// <inheritdoc />
    public LoginResponseDto CreateToken(Account account)
    {
        DateTime expiresAtUtc = DateTime.UtcNow.AddMinutes(_options.TokenMinutes);
        SymmetricSecurityKey signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey!));

        // only the id goes in the token. anyone holding a token can read what's in it, so no email
        SecurityTokenDescriptor descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Subject = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, account.Id.ToString())]),
            Expires = expiresAtUtc,
            SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256)
        };

        return new LoginResponseDto
        {
            AccountId = account.Id,
            Email = account.Email,
            Token = new JsonWebTokenHandler().CreateToken(descriptor),
            ExpiresAtUtc = expiresAtUtc
        };
    }
}
