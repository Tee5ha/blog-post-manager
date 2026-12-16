using BlogManager.Api.Auth;
using BlogManager.Api.RateLimiting;
using BlogManager.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace BlogManager.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
public sealed class AuthController(IAuthService auth, IOptions<RefreshTokenCookieOptions> cookieOptions) : ControllerBase
{
    private readonly bool _secureCookie = cookieOptions.Value.RefreshCookieSecure;

    [HttpPost("register")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var session = await auth.RegisterAsync(request, cancellationToken);
        RefreshTokenCookie.Write(Response, session.RefreshToken, session.RefreshTokenExpiresAt, _secureCookie);
        return Created("/api/v1/auth/me", session.Response);
    }

    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken) =>
        IssueCookie(await auth.LoginAsync(request, cancellationToken));

    [HttpPost("refresh")]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken cancellationToken)
    {
        try
        {
            return IssueCookie(await auth.RefreshAsync(RefreshTokenCookie.Read(Request), cancellationToken));
        }
        catch (Application.Common.UnauthorizedException)
        {
            RefreshTokenCookie.Clear(Response, _secureCookie);
            throw;
        }
    }

    [HttpPost("logout")]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await auth.LogoutAsync(RefreshTokenCookie.Read(Request), cancellationToken);
        RefreshTokenCookie.Clear(Response, _secureCookie);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<UserDto>> Me(CancellationToken cancellationToken) =>
        Ok(await auth.GetCurrentUserAsync(cancellationToken));

    private ActionResult<AuthResponse> IssueCookie(AuthSession session)
    {
        RefreshTokenCookie.Write(Response, session.RefreshToken, session.RefreshTokenExpiresAt, _secureCookie);
        return Ok(session.Response);
    }
}
