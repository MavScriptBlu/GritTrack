using GritTrack.Api.Configuration;
using GritTrack.Api.DTOs;
using GritTrack.Api.Models;
using GritTrack.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace GritTrack.Api.Controllers;

/// <summary>Sign up and sign in. Thin on purpose: the account and token services do the real work.</summary>
[ApiController]
[Route("api/auth")]
[EnableRateLimiting(AuthPolicies.LoginAttempts)]
public class AuthController : ControllerBase
{
    // /* ---------- setup ---------- */

    private readonly IAccountService _accountService;
    private readonly IJwtTokenService _tokenService;
    private readonly AuthOptions _options;
    private readonly ILogger<AuthController> _logger;

    /// <summary>Gets the account and token services, the auth settings and a logger handed in by the app.</summary>
    public AuthController(IAccountService accountService, IJwtTokenService tokenService, IOptions<AuthOptions> options, ILogger<AuthController> logger)
    {
        _accountService = accountService;
        _tokenService = tokenService;
        _options = options.Value;
        _logger = logger;
    }

    // /* ---------- signing up ---------- */

    /// <summary>POST /api/auth/register. 201 with a token (you're signed in right away), 400 for a bad field, 409 if the email is taken.</summary>
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<LoginResponseDto>> Register(RegisterRequestDto request, CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
            return AuthIsOffProblem();

        Account? account = await _accountService.RegisterAsync(request.Email, request.Password, cancellationToken);
        if (account is null)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Email already used",
                detail: "There's already an account with that email. Try signing in instead.");
        }

        return StatusCode(StatusCodes.Status201Created, _tokenService.CreateToken(account));
    }

    // /* ---------- signing in ---------- */

    /// <summary>POST /api/auth/login. 200 with a token, 400 if a field is missing, 401 for a wrong email or password.</summary>
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<LoginResponseDto>> Login(LoginRequestDto request, CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
            return AuthIsOffProblem();

        Account? account = await _accountService.CheckPasswordAsync(request.Email, request.Password, cancellationToken);
        if (account is null)
        {
            // log that it happened, never what was typed: no email, no password
            _logger.LogWarning("Login failed");

            // same message for a wrong email and a wrong password on purpose
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Login failed",
                detail: "Email or password is wrong.");
        }

        return Ok(_tokenService.CreateToken(account));
    }

    // /* ---------- helpers ---------- */

    /// <summary>The 404 for when auth is off: there's nothing to sign up for or log in to.</summary>
    private ObjectResult AuthIsOffProblem() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Authentication is turned off",
        detail: "Nothing needs a token while Auth:Enabled is false.");
}
