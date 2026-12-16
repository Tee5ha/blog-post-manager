using System.Net;
using System.Net.Http.Json;
using BlogManager.Application.Common;
using BlogManager.Application.Posts;
using BlogManager.Domain.Posts;
using BlogManager.IntegrationTests.Support;

namespace BlogManager.IntegrationTests;

public sealed class PostsCrudTests(PostgresFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task Full_crud_round_trip_over_http()
    {
        var client = await NewUserAsync();
        var title = $"Round trip {Guid.NewGuid():N}";

        var create = await client.PostAsJsonAsync("/api/v1/posts", PostBody(title, tags: ["Testing", "testing", "http"]), Ct);
        create.StatusCode.ShouldBe(HttpStatusCode.Created);
        create.Headers.Location!.AbsolutePath.ShouldStartWith("/api/v1/posts/");
        create.Headers.ETag.ShouldNotBeNull();
        var created = (await create.Content.ReadFromJsonAsync<PostDto>(Json, Ct))!;
        created.Tags.ShouldBe(["http", "testing"]);
        created.ExcerptIsGenerated.ShouldBeTrue();

        var bySlug = await Anonymous().GetFromJsonAsync<PostDto>($"/api/v1/posts/by-slug/{created.Slug}", Json, Ct);
        bySlug!.Id.ShouldBe(created.Id);

        var get = await client.GetAsync(create.Headers.Location, Ct);
        var etag = get.Headers.ETag!.Tag;

        using var update = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/posts/{created.Id}")
        {
            Content = JsonContent.Create(PostBody(title + " edited", "draft", ["http"])),
        };
        update.Headers.IfMatch.ParseAdd(etag);
        var updated = await client.SendAsync(update, Ct);
        updated.StatusCode.ShouldBe(HttpStatusCode.OK);
        updated.Headers.ETag!.Tag.ShouldNotBe(etag);
        var edited = (await updated.Content.ReadFromJsonAsync<PostDto>(Json, Ct))!;
        edited.Title.ShouldBe(title + " edited");
        edited.Status.ShouldBe(PostStatus.Draft);
        edited.Slug.ShouldBe(created.Slug);

        (await client.DeleteAsync($"/api/v1/posts/{created.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.GetAsync($"/api/v1/posts/{created.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Same_title_gets_a_unique_slug()
    {
        var client = await NewUserAsync();
        var title = $"Duplicate {Guid.NewGuid():N}";

        var (first, _) = await CreatePostAsync(client, PostBody(title));
        var (second, _) = await CreatePostAsync(client, PostBody(title));

        second.Slug.ShouldBe($"{first.Slug}-2");
    }

    [Fact]
    public async Task Tags_endpoint_counts_published_posts()
    {
        var tags = await Anonymous().GetFromJsonAsync<List<TagDto>>("/api/v1/tags", Json, Ct);

        tags.ShouldNotBeNull();
        tags.ShouldContain(t => t.Name == "payments" && t.PostCount >= 3);
        tags.ShouldNotContain(t => t.Name == "crypto");
    }

    [Fact]
    public async Task Seeded_list_is_paged_in_the_database()
    {
        var page = await Anonymous().GetFromJsonAsync<PagedResponse<PostSummaryDto>>("/api/v1/posts?pageSize=3&page=2", Json, Ct);

        page!.Items.Count.ShouldBe(3);
        page.Page.ShouldBe(2);
        page.PageSize.ShouldBe(3);
        page.TotalPages.ShouldBe((int)Math.Ceiling(page.TotalCount / 3.0));
        page.Items.ShouldAllBe(p => p.Status == PostStatus.Published);
    }
}
