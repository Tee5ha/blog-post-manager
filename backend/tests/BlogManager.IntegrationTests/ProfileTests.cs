using System.Net;
using System.Net.Http.Json;
using BlogManager.Application.Auth;
using BlogManager.Application.Common;
using BlogManager.Application.Posts;
using BlogManager.Application.Profiles;
using BlogManager.IntegrationTests.Support;

namespace BlogManager.IntegrationTests;

public sealed class ProfileTests(PostgresFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task Writer_page_shows_profile_and_only_published_posts()
    {
        var writer = await NewUserAsync();
        var me = await writer.GetFromJsonAsync<UserDto>("/api/v1/auth/me", Json, Ct);
        var (published, _) = await CreatePostAsync(writer, PostBody());
        await CreatePostAsync(writer, PostBody(status: "draft"));

        var update = await writer.PutAsJsonAsync("/api/v1/me/profile", new UpdateProfileRequest("Renamed Writer", "Covers payments."), Ct);
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await update.Content.ReadFromJsonAsync<UserDto>(Json, Ct))!.Bio.ShouldBe("Covers payments.");

        var profile = await Anonymous().GetFromJsonAsync<WriterProfileDto>($"/api/v1/writers/{me!.Id}", Json, Ct);
        profile!.DisplayName.ShouldBe("Renamed Writer");
        profile.Bio.ShouldBe("Covers payments.");
        profile.PublishedPostCount.ShouldBe(1);

        var posts = await Anonymous().GetFromJsonAsync<PagedResponse<PostSummaryDto>>($"/api/v1/posts?authorId={me.Id}", Json, Ct);
        posts!.Items.ShouldHaveSingleItem().Id.ShouldBe(published.Id);
        posts.Items[0].Author.DisplayName.ShouldBe("Renamed Writer");
    }

    [Fact]
    public async Task Unknown_writer_is_not_found()
    {
        (await Anonymous().GetAsync($"/api/v1/writers/{Guid.NewGuid()}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Profile_update_is_validated_and_needs_sign_in()
    {
        (await Anonymous().PutAsJsonAsync("/api/v1/me/profile", new UpdateProfileRequest("Name", null), Ct)).StatusCode
            .ShouldBe(HttpStatusCode.Unauthorized);

        var client = await NewUserAsync();
        var response = await client.PutAsJsonAsync("/api/v1/me/profile", new UpdateProfileRequest(" ", null), Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ProblemAsync(response)).GetProperty("errors").TryGetProperty("displayName", out _).ShouldBeTrue();
    }
}
