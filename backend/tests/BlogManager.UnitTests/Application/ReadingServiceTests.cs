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
    public async Task Bookmarking_a_published_post_saves_it_once()
    {
        var post = StoredPost();

        await _service.AddBookmarkAsync(post.Id, Ct);

        _reading.Received(1).Add(Arg.Is<Bookmark>(b => b.UserId == ReaderId && b.PostId == post.Id && b.CreatedAt == FixedClock.Start));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Bookmarking_twice_is_a_no_op()
    {
        var post = StoredPost();
        _reading.FindBookmarkAsync(ReaderId, post.Id, Arg.Any<CancellationToken>()).Returns(Bookmark.Create(ReaderId, post.Id, FixedClock.Start));

        await _service.AddBookmarkAsync(post.Id, Ct);

        _reading.DidNotReceive().Add(Arg.Any<Bookmark>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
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
    public async Task First_save_creates_a_note_and_later_saves_edit_it()
    {
        var post = StoredPost();
        PostNote? stored = null;
        _reading.When(r => r.Add(Arg.Any<PostNote>())).Do(call => stored = call.Arg<PostNote>());

        var created = await _service.SaveNoteAsync(post.Id, new SaveNoteRequest("  First thought  "), Ct);
        created.Body.ShouldBe("First thought");

        _reading.FindNoteAsync(ReaderId, post.Id, Arg.Any<CancellationToken>()).Returns(stored);
        _clock.Advance(TimeSpan.FromHours(1));

        var edited = await _service.SaveNoteAsync(post.Id, new SaveNoteRequest("Changed my mind"), Ct);

        edited.Body.ShouldBe("Changed my mind");
        edited.CreatedAt.ShouldBe(FixedClock.Start);
        edited.UpdatedAt.ShouldBe(FixedClock.Start.AddHours(1));
        _reading.Received(1).Add(Arg.Any<PostNote>());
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
