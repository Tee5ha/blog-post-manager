using BlogManager.Api.RateLimiting;
using BlogManager.Application.Assist;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BlogManager.Api.Controllers;

[ApiController]
[Route("api/v1/assist")]
[Authorize]
[EnableRateLimiting(RateLimitPolicies.Assist)]
public sealed class AssistController(IAssistService assist) : ControllerBase
{
    [HttpPost("suggestions")]
    [ProducesResponseType<ContentSuggestions>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<ActionResult<ContentSuggestions>> Suggest(SuggestionRequest request, CancellationToken cancellationToken) =>
        Ok(await assist.SuggestAsync(request, cancellationToken));
}
