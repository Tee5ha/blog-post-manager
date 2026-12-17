using BlogManager.Api.RateLimiting;
using BlogManager.Application.Auth;
using BlogManager.Application.Profiles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BlogManager.Api.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class ProfilesController(IProfileService profiles) : ControllerBase
{
    [HttpGet("writers/{id:guid}")]
    [ProducesResponseType<WriterProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<WriterProfileDto>> GetWriter(Guid id, CancellationToken cancellationToken) =>
        Ok(await profiles.GetWriterAsync(id, cancellationToken));

    [HttpPut("me/profile")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<UserDto>> UpdateMyProfile(UpdateProfileRequest request, CancellationToken cancellationToken) =>
        Ok(await profiles.UpdateMyProfileAsync(request, cancellationToken));
}
