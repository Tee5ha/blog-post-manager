using System.Net;
using System.Net.Http.Json;
using BlogManager.IntegrationTests.Support;

namespace BlogManager.IntegrationTests;

public sealed class AuthorizationTests(PostgresFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task Anonymous_writes_are_unauthorized()
    {
        var response = await Anonymous().PostAsJsonAsync("/api/v1/posts", PostBody(), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ProblemAsync(response)).GetProperty("status").GetInt32().ShouldBe(401);
    }

    [Fact]
    public async Task Another_users_published_post_is_forbidden_to_change()
    {
        var (post, etag) = await CreatePostAsync(await NewUserAsync(), PostBody());
        var intruder = await NewUserAsync();

        using var update = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/posts/{post.Id}") { Content = JsonContent.Create(PostBody()) };
        update.Headers.IfMatch.ParseAdd(etag);

        (await intruder.SendAsync(update, Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await intruder.DeleteAsync($"/api/v1/posts/{post.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Another_users_draft_looks_like_it_does_not_exist()
    {
        var (draft, _) = await CreatePostAsync(await NewUserAsync(), PostBody(status: "draft"));
        var stranger = await NewUserAsync();

        (await stranger.GetAsync($"/api/v1/posts/{draft.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await Anonymous().GetAsync($"/api/v1/posts/by-slug/{draft.Slug}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await stranger.DeleteAsync($"/api/v1/posts/{draft.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Admin_can_see_and_delete_any_post()
    {
        var (draft, _) = await CreatePostAsync(await NewUserAsync(), PostBody(status: "draft"));
        var admin = await SignedInAsync(AdminEmail, AdminPassword);

        (await admin.GetAsync($"/api/v1/posts/{draft.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.DeleteAsync($"/api/v1/posts/{draft.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Tampered_tokens_are_rejected()
    {
        var client = Anonymous();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "eyJhbGciOiJub25lIn0.eyJzdWIiOiJ4In0.");

        (await client.GetAsync("/api/v1/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
