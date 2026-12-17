using BlogManager.Application.Common;
using BlogManager.Application.Posts;
using BlogManager.Application.Reading;
using BlogManager.Domain.Posts;
using BlogManager.Domain.Reading;
using BlogManager.UnitTests.Support;
using FluentValidation;
using NSubstitute;

namespace BlogManager.UnitTests.Application;

public sealed class ReadingServiceTests
{
    private static readonly Guid ReaderId = Guid.NewGuid();

    private readonly IReadingRepository _reading = Substitute.For<IReadingRepository>();
    private readonly IPostRepository _posts = Substitute.For<IPostRepository>();
    private readonly IPostAuthorization _authorization = Substitute.For<IPostAuthorization>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly FixedClock _clock = new();
    private readonly ReadingService _service;

    public ReadingServiceTests()
    {
        _currentUser.UserId.Returns(ReaderId);
        _service = new ReadingService(
            _reading,
            _posts,
            _authorization,
            _unitOfWork,
            _currentUser,
            _clock,
            new SaveNoteRequestValidator(),
            new LibraryQueryValidator());
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Post StoredPost(PostStatus status = PostStatus.Published)
    {
        var post = TestData.Post(status: status);
        _posts.FindByIdAsync(post.Id, Arg.Any<CancellationToken>()).Returns(post);
        return post;
    }

    [Fact]
    public async Task Reading_list_requires_a_signed_in_user()
    {
        _currentUser.UserId.Returns((Guid?)null);

        await Should.ThrowAsync<UnauthorizedException>(() => _service.AddBookmarkAsync(Guid.NewGuid(), Ct));
        await Should.ThrowAsync<UnauthorizedException>(() => _service.ListNotesAsync(new LibraryQuery(), Ct));
    }

    [Fact]
    public async Task Bookmarking_a_published_post_adds_it_idempotently()
    {
        var post = StoredPost();

        await _service.AddBookmarkAsync(post.Id, Ct);

        await _reading.Received(1).AddBookmarkAsync(
            Arg.Is<Bookmark>(b => b.UserId == ReaderId && b.PostId == post.Id && b.CreatedAt == FixedClock.Start),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Someone_elses_draft_cannot_be_bookmarked_or_annotated()
    {
        var draft = StoredPost(PostStatus.Draft);
        _authorization.CanManageAsync(draft).Returns(false);

        await Should.ThrowAsync<NotFoundException>(() => _service.AddBookmarkAsync(draft.Id, Ct));
        await Should.ThrowAsync<NotFoundException>(() => _service.SaveNoteAsync(draft.Id, new SaveNoteRequest("Thoughts"), Ct));
    }

    [Fact]
    public async Task Missing_post_is_not_found()
    {
        await Should.ThrowAsync<NotFoundException>(() => _service.GetStateAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task Removing_a_missing_bookmark_succeeds_quietly()
    {
        await _service.RemoveBookmarkAsync(Guid.NewGuid(), Ct);

        _reading.DidNotReceive().Remove(Arg.Any<Bookmark>());
    }

    [Fact]
    public async Task Saving_a_note_upserts_the_trimmed_body()
    {
        var post = StoredPost();
        _reading.UpsertNoteAsync(Arg.Any<PostNote>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<PostNote>());

        var saved = await _service.SaveNoteAsync(post.Id, new SaveNoteRequest("  First thought  "), Ct);

        saved.Body.ShouldBe("First thought");
        await _reading.Received(1).UpsertNoteAsync(
            Arg.Is<PostNote>(n => n.UserId == ReaderId && n.PostId == post.Id && n.UpdatedAt == FixedClock.Start),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Empty_notes_are_rejected(string? body)
    {
        var ex = await Should.ThrowAsync<ValidationException>(() => _service.SaveNoteAsync(Guid.NewGuid(), new SaveNoteRequest(body), Ct));

        ex.Errors.ShouldContain(e => e.PropertyName == "Body");
    }

    [Fact]
    public async Task Overlong_note_is_rejected()
    {
        var body = new string('x', PostNote.BodyMaxLength + 1);

        await Should.ThrowAsync<ValidationException>(() => _service.SaveNoteAsync(Guid.NewGuid(), new SaveNoteRequest(body), Ct));
    }

    [Fact]
    public async Task State_reports_bookmark_and_note()
    {
        var post = StoredPost();
        _reading.FindBookmarkAsync(ReaderId, post.Id, Arg.Any<CancellationToken>()).Returns(Bookmark.Create(ReaderId, post.Id, FixedClock.Start));
        _reading.FindNoteAsync(ReaderId, post.Id, Arg.Any<CancellationToken>()).Returns(PostNote.Create(ReaderId, post.Id, "Noted", FixedClock.Start));

        var state = await _service.GetStateAsync(post.Id, Ct);

        state.IsBookmarked.ShouldBeTrue();
        state.BookmarkedAt.ShouldBe(FixedClock.Start);
        state.Note!.Body.ShouldBe("Noted");
    }

    [Fact]
    public async Task Library_paging_is_validated()
    {
        await Should.ThrowAsync<ValidationException>(() => _service.ListBookmarksAsync(new LibraryQuery { PageSize = 0 }, Ct));
    }
}
