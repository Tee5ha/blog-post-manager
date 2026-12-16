using BlogManager.Api.RateLimiting;
using BlogManager.Application.Common;
using BlogManager.Application.Reading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BlogManager.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/me")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
public sealed class ReadingController(IReadingService reading) : ControllerBase
{
    [HttpGet("reading/{postId:guid}")]
    [ProducesResponseType<ReadingStateDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ReadingStateDto>> GetState(Guid postId, CancellationToken cancellationToken) =>
        Ok(await reading.GetStateAsync(postId, cancellationToken));

    [HttpGet("bookmarks")]
    [ProducesResponseType<PagedResponse<BookmarkDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResponse<BookmarkDto>>> ListBookmarks([FromQuery] LibraryQuery query, CancellationToken cancellationToken) =>
        Ok(await reading.ListBookmarksAsync(query, cancellationToken));

    [HttpPut("bookmarks/{postId:guid}")]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> AddBookmark(Guid postId, CancellationToken cancellationToken)
    {
        await reading.AddBookmarkAsync(postId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("bookmarks/{postId:guid}")]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveBookmark(Guid postId, CancellationToken cancellationToken)
    {
        await reading.RemoveBookmarkAsync(postId, cancellationToken);
        return NoContent();
    }

    [HttpGet("notes")]
    [ProducesResponseType<PagedResponse<NotedPostDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResponse<NotedPostDto>>> ListNotes([FromQuery] LibraryQuery query, CancellationToken cancellationToken) =>
        Ok(await reading.ListNotesAsync(query, cancellationToken));

    [HttpPut("notes/{postId:guid}")]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    [ProducesResponseType<NoteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<NoteDto>> SaveNote(Guid postId, SaveNoteRequest request, CancellationToken cancellationToken) =>
        Ok(await reading.SaveNoteAsync(postId, request, cancellationToken));

    [HttpDelete("notes/{postId:guid}")]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteNote(Guid postId, CancellationToken cancellationToken)
    {
        await reading.DeleteNoteAsync(postId, cancellationToken);
        return NoContent();
    }
}
