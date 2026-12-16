using System.Net;
using System.Net.Http.Json;
using BlogManager.Application.Common;
using BlogManager.Application.Reading;
using BlogManager.IntegrationTests.Support;

namespace BlogManager.IntegrationTests;

public sealed class ReadingListTests(PostgresFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task Bookmarks_and_notes_round_trip()
    {
        var author = await NewUserAsync();
        var (post, _) = await CreatePostAsync(author, PostBody());
        var reader = await NewUserAsync();

        (await reader.PutAsync($"/api/v1/me/bookmarks/{post.Id}", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await reader.PutAsync($"/api/v1/me/bookmarks/{post.Id}", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var save = await reader.PutAsJsonAsync($"/api/v1/me/notes/{post.Id}", new SaveNoteRequest("Strong argument, weak ending."), Ct);
        save.StatusCode.ShouldBe(HttpStatusCode.OK);

        var state = await reader.GetFromJsonAsync<ReadingStateDto>($"/api/v1/me/reading/{post.Id}", Json, Ct);
        state!.IsBookmarked.ShouldBeTrue();
        state.Note!.Body.ShouldBe("Strong argument, weak ending.");

        var bookmarks = await reader.GetFromJsonAsync<PagedResponse<BookmarkDto>>("/api/v1/me/bookmarks", Json, Ct);
        var bookmark = bookmarks!.Items.ShouldHaveSingleItem();
        bookmark.Post.Id.ShouldBe(post.Id);
        bookmark.HasNote.ShouldBeTrue();

        var notes = await reader.GetFromJsonAsync<PagedResponse<NotedPostDto>>("/api/v1/me/notes", Json, Ct);
        notes!.Items.ShouldHaveSingleItem().IsBookmarked.ShouldBeTrue();

        (await reader.DeleteAsync($"/api/v1/me/bookmarks/{post.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await reader.DeleteAsync($"/api/v1/me/notes/{post.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var cleared = await reader.GetFromJsonAsync<ReadingStateDto>($"/api/v1/me/reading/{post.Id}", Json, Ct);
        cleared!.IsBookmarked.ShouldBeFalse();
        cleared.Note.ShouldBeNull();
    }

    [Fact]
    public async Task Notes_are_private_even_from_admins_and_the_author()
    {
        var author = await NewUserAsync();
        var (post, _) = await CreatePostAsync(author, PostBody());
        var reader = await NewUserAsync();
        await reader.PutAsJsonAsync($"/api/v1/me/notes/{post.Id}", new SaveNoteRequest("Only mine"), Ct);

        var admin = await SignedInAsync(AdminEmail, AdminPassword);
        foreach (var other in new[] { author, admin })
        {
            var state = await other.GetFromJsonAsync<ReadingStateDto>($"/api/v1/me/reading/{post.Id}", Json, Ct);
            state!.Note.ShouldBeNull();
            var notes = await other.GetFromJsonAsync<PagedResponse<NotedPostDto>>("/api/v1/me/notes", Json, Ct);
            notes!.Items.ShouldNotContain(n => n.Post.Id == post.Id);
        }
    }

    [Fact]
    public async Task Drafts_of_other_writers_cannot_be_bookmarked()
    {
        var author = await NewUserAsync();
        var (draft, _) = await CreatePostAsync(author, PostBody(status: "draft"));
        var reader = await NewUserAsync();

        (await reader.PutAsync($"/api/v1/me/bookmarks/{draft.Id}", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await reader.PutAsJsonAsync($"/api/v1/me/notes/{draft.Id}", new SaveNoteRequest("x"), Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Deleted_posts_drop_out_of_the_reading_list()
    {
        var author = await NewUserAsync();
        var (post, _) = await CreatePostAsync(author, PostBody());
        var reader = await NewUserAsync();
        await reader.PutAsync($"/api/v1/me/bookmarks/{post.Id}", null, Ct);

        await author.DeleteAsync($"/api/v1/posts/{post.Id}", Ct);

        var bookmarks = await reader.GetFromJsonAsync<PagedResponse<BookmarkDto>>("/api/v1/me/bookmarks", Json, Ct);
        bookmarks!.TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task Empty_note_is_a_validation_problem()
    {
        var author = await NewUserAsync();
        var (post, _) = await CreatePostAsync(author, PostBody());

        var response = await author.PutAsJsonAsync($"/api/v1/me/notes/{post.Id}", new SaveNoteRequest("  "), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ProblemAsync(response)).GetProperty("errors").TryGetProperty("body", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Reading_list_needs_sign_in()
    {
        (await Anonymous().GetAsync("/api/v1/me/bookmarks", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await Anonymous().PutAsync($"/api/v1/me/bookmarks/{Guid.NewGuid()}", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
