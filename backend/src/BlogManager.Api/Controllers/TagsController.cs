using BlogManager.Application.Posts;
using Microsoft.AspNetCore.Mvc;

namespace BlogManager.Api.Controllers;

[ApiController]
[Route("api/v1/tags")]
[Produces("application/json")]
public sealed class TagsController(IPostService posts) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TagDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TagDto>>> List(CancellationToken cancellationToken) =>
        Ok(await posts.GetTagsAsync(cancellationToken));
}
