using System.Net;
using System.Net.Http.Json;
using BlogManager.Application.Common;
using BlogManager.Application.Posts;
using BlogManager.IntegrationTests.Support;

namespace BlogManager.IntegrationTests;

public sealed class SoftDeleteTests(PostgresFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task Deleted_post_disappears_and_can_be_restored()
    {
        var client = await NewUserAsync();
        var (post, _) = await CreatePostAsync(client, PostBody());

        (await client.DeleteAsync($"/api/v1/posts/{post.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await Anonymous().GetAsync($"/api/v1/posts/by-slug/{post.Slug}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var list = await Anonymous().GetFromJsonAsync<PagedResponse<PostSummaryDto>>($"/api/v1/posts?search={post.Title}", Json, Ct);
        list!.TotalCount.ShouldBe(0);

        var restore = await client.PostAsync($"/api/v1/posts/{post.Id}/restore", null, Ct);
        restore.StatusCode.ShouldBe(HttpStatusCode.OK);
        restore.Headers.ETag.ShouldNotBeNull();
        (await Anonymous().GetAsync($"/api/v1/posts/by-slug/{post.Slug}", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Only_the_owner_can_restore()
    {
        var owner = await NewUserAsync();
        var (post, _) = await CreatePostAsync(owner, PostBody());
        await owner.DeleteAsync($"/api/v1/posts/{post.Id}", Ct);

        var stranger = await NewUserAsync();
        (await stranger.PostAsync($"/api/v1/posts/{post.Id}/restore", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Restoring_a_live_post_is_not_found()
    {
        var client = await NewUserAsync();
        var (post, _) = await CreatePostAsync(client, PostBody());

        (await client.PostAsync($"/api/v1/posts/{post.Id}/restore", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
