using System.Net;
using System.Net.Http.Json;
using BlogManager.IntegrationTests.Support;

namespace BlogManager.IntegrationTests;

public sealed class ConcurrencyTests(PostgresFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task Update_without_if_match_is_precondition_required()
    {
        var client = await NewUserAsync();
        var (post, _) = await CreatePostAsync(client, PostBody());

        var response = await client.PutAsJsonAsync($"/api/v1/posts/{post.Id}", PostBody(), Ct);

        response.StatusCode.ShouldBe((HttpStatusCode)428);
        (await ProblemAsync(response)).GetProperty("status").GetInt32().ShouldBe(428);
    }

    [Fact]
    public async Task Second_writer_with_the_old_etag_gets_precondition_failed()
    {
        var client = await NewUserAsync();
        var (post, etag) = await CreatePostAsync(client, PostBody());

        (await PutAsync(client, post.Id, etag)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var stale = await PutAsync(client, post.Id, etag);

        stale.StatusCode.ShouldBe(HttpStatusCode.PreconditionFailed);
        (await ProblemAsync(stale)).GetProperty("status").GetInt32().ShouldBe(412);
    }

    [Fact]
    public async Task Garbage_etag_is_precondition_failed()
    {
        var client = await NewUserAsync();
        var (post, _) = await CreatePostAsync(client, PostBody());

        (await PutAsync(client, post.Id, "\"not-a-version\"")).StatusCode.ShouldBe(HttpStatusCode.PreconditionFailed);
    }

    private static Task<HttpResponseMessage> PutAsync(HttpClient client, Guid id, string etag)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/posts/{id}") { Content = JsonContent.Create(PostBody()) };
        request.Headers.IfMatch.ParseAdd(etag);
        return client.SendAsync(request, Ct);
    }
}
