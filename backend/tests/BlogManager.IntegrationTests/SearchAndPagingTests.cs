using System.Net.Http.Json;
using BlogManager.Application.Common;
using BlogManager.Application.Posts;
using BlogManager.Domain.Posts;
using BlogManager.IntegrationTests.Support;

namespace BlogManager.IntegrationTests;

public sealed class SearchAndPagingTests(PostgresFixture database) : ApiTestBase(database)
{
    private static Task<PagedResponse<PostSummaryDto>?> ListAsync(HttpClient client, string query) =>
        client.GetFromJsonAsync<PagedResponse<PostSummaryDto>>($"/api/v1/posts?{query}", Json, Ct);

    [Fact]
    public async Task Search_is_case_insensitive_across_title_and_content()
    {
        var byTitle = await ListAsync(Anonymous(), "search=LEDGERS");
        var byContent = await ListAsync(Anonymous(), "search=mutual%20tls");

        byTitle!.Items.ShouldContain(p => p.Slug == "designing-ledgers-that-never-lose-a-cent");
        byContent!.Items.ShouldContain(p => p.Slug == "a-field-guide-to-open-banking-apis");
    }

    [Fact]
    public async Task Like_wildcards_in_search_are_treated_literally()
    {
        var result = await ListAsync(Anonymous(), "search=%25%25%25");

        result!.TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task Tag_filter_and_title_sort()
    {
        var result = await ListAsync(Anonymous(), "tag=accounting&sort=title&pageSize=50");

        result!.Items.ShouldAllBe(p => p.Tags.Contains("accounting"));
        result.Items.Select(p => p.Title).ShouldBe(result.Items.Select(p => p.Title).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Newest_and_oldest_are_opposite_orders()
    {
        var newest = await ListAsync(Anonymous(), "sort=newest&pageSize=50&tag=guides");
        var oldest = await ListAsync(Anonymous(), "sort=oldest&pageSize=50&tag=guides");

        newest!.Items.Select(p => p.Id).Reverse().ShouldBe(oldest!.Items.Select(p => p.Id));
    }

    [Fact]
    public async Task My_posts_include_drafts_while_the_public_list_does_not()
    {
        var client = await NewUserAsync();
        var (draft, _) = await CreatePostAsync(client, PostBody(status: "draft"));

        var mine = await ListAsync(client, "author=me");
        var publicList = await ListAsync(Anonymous(), $"search={draft.Title}");

        mine!.Items.ShouldContain(p => p.Id == draft.Id && p.Status == PostStatus.Draft);
        mine.TotalCount.ShouldBe(1);
        publicList!.TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task My_posts_require_sign_in()
    {
        var response = await Anonymous().GetAsync("/api/v1/posts?author=me", Ct);

        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.Unauthorized);
    }
}
