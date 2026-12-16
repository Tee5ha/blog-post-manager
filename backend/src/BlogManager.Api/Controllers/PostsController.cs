using BlogManager.Api.Http;
using BlogManager.Api.RateLimiting;
using BlogManager.Application.Common;
using BlogManager.Application.Posts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BlogManager.Api.Controllers;

[ApiController]
[Route("api/v1/posts")]
[Produces("application/json")]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
public sealed class PostsController(IPostService posts) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResponse<PostSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<PagedResponse<PostSummaryDto>>> List([FromQuery] PostListQuery query, CancellationToken cancellationToken) =>
        Ok(await posts.ListAsync(query, cancellationToken));

    [HttpGet("{id:guid}", Name = "GetPostById")]
    [ProducesResponseType<PostDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<PostDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        WithETag(await posts.GetByIdAsync(id, cancellationToken));

    [HttpGet("by-slug/{slug}")]
    [ProducesResponseType<PostDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<PostDto>> GetBySlug(string slug, CancellationToken cancellationToken) =>
        WithETag(await posts.GetBySlugAsync(slug, cancellationToken));

    [HttpPost]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    [ProducesResponseType<PostDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<PostDto>> Create(SavePostRequest request, CancellationToken cancellationToken)
    {
        var created = await posts.CreateAsync(request, cancellationToken);
        Response.Headers.ETag = ETags.Format(created.Version);
        return CreatedAtRoute("GetPostById", new { id = created.Value.Id }, created.Value);
    }

    [HttpPut("{id:guid}")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    [ProducesResponseType<PostDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired, "application/problem+json")]
    public async Task<ActionResult<PostDto>> Update(Guid id, SavePostRequest request, CancellationToken cancellationToken) =>
        WithETag(await posts.UpdateAsync(id, request, ETags.ParseIfMatch(Request), cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await posts.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/restore")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    [ProducesResponseType<PostDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<PostDto>> Restore(Guid id, CancellationToken cancellationToken) =>
        WithETag(await posts.RestoreAsync(id, cancellationToken));

    private ActionResult<PostDto> WithETag(Versioned<PostDto> post)
    {
        Response.Headers.ETag = ETags.Format(post.Version);
        return Ok(post.Value);
    }
}
