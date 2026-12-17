using BlogManager.Application.Common;
using BlogManager.Application.Posts;
using BlogManager.Domain.Posts;
using BlogManager.UnitTests.Support;
using FluentValidation;
using NSubstitute;

namespace BlogManager.UnitTests.Application;

public sealed class PostServiceTests
{
    private static readonly Guid AuthorId = Guid.NewGuid();

    private readonly IPostRepository _posts = Substitute.For<IPostRepository>();
    private readonly ITagRepository _tags = Substitute.For<ITagRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IPostAuthorization _authorization = Substitute.For<IPostAuthorization>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly FixedClock _clock = new();
    private readonly PostService _service;

    public PostServiceTests()
    {
        _currentUser.UserId.Returns(AuthorId);
        _tags.GetOrCreateAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<IReadOnlyCollection<string>>().Select(name => new Tag(name)).ToList());
        _posts.GetSlugsStartingWithAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns([]);

        _service = new PostService(
            _posts,
            _tags,
            _unitOfWork,
            _authorization,
            _currentUser,
            _clock,
            new SavePostRequestValidator(),
            new PostListQueryValidator());
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static SavePostRequest ValidRequest(PostStatus status = PostStatus.Published, params string[] tags) =>
        new("Hello World", TestData.ValidContent, null, tags, status);

    private void ReturnStoredPostOnReload()
    {
        _posts.When(p => p.Add(Arg.Any<Post>()))
            .Do(call => _posts.FindByIdAsync(call.Arg<Post>().Id, Arg.Any<CancellationToken>()).Returns(call.Arg<Post>()));
    }

    [Fact]
    public async Task Create_requires_a_signed_in_user()
    {
        _currentUser.UserId.Returns((Guid?)null);

        await Should.ThrowAsync<UnauthorizedException>(() => _service.CreateAsync(ValidRequest(), Ct));
        _posts.DidNotReceive().Add(Arg.Any<Post>());
    }

    [Fact]
    public async Task Create_rejects_invalid_requests_before_touching_storage()
    {
        var request = new SavePostRequest("Hi", "short", null, null, null);

        var ex = await Should.ThrowAsync<ValidationException>(() => _service.CreateAsync(request, Ct));

        ex.Errors.Select(e => e.PropertyName).ShouldBe(["Title", "Content", "Status"], ignoreOrder: true);
        _posts.DidNotReceive().Add(Arg.Any<Post>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_saves_the_post_for_the_current_user()
    {
        ReturnStoredPostOnReload();

        var result = await _service.CreateAsync(ValidRequest(PostStatus.Published, "Payments", "payments", "api"), Ct);

        result.Value.Author.Id.ShouldBe(AuthorId);
        result.Value.Slug.ShouldBe("hello-world");
        result.Value.PublishedAt.ShouldBe(_clock.UtcNow);
        result.Value.Tags.ShouldBe(["api", "payments"]);
        await _tags.Received(1).GetOrCreateAsync(
            Arg.Is<IReadOnlyCollection<string>>(names => names.Count == 2),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_appends_a_suffix_when_the_slug_is_taken()
    {
        ReturnStoredPostOnReload();
        _posts.GetSlugsStartingWithAsync("hello-world", Arg.Any<CancellationToken>()).Returns(["hello-world", "hello-world-2"]);

        var result = await _service.CreateAsync(ValidRequest(), Ct);

        result.Value.Slug.ShouldBe("hello-world-3");
    }

    [Fact]
    public async Task Create_draft_has_no_published_date()
    {
        ReturnStoredPostOnReload();
        _authorization.CanManageAsync(Arg.Any<Post>()).Returns(true);

        var result = await _service.CreateAsync(ValidRequest(PostStatus.Draft), Ct);

        result.Value.PublishedAt.ShouldBeNull();
    }

    [Fact]
    public async Task Get_returns_not_found_for_a_missing_post()
    {
        await Should.ThrowAsync<NotFoundException>(() => _service.GetByIdAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task Drafts_are_hidden_from_everyone_but_their_managers()
    {
        var draft = TestData.Post(AuthorId, PostStatus.Draft);
        _posts.FindBySlugAsync(draft.Slug, Arg.Any<CancellationToken>()).Returns(draft);

        _authorization.CanManageAsync(draft).Returns(false);
        await Should.ThrowAsync<NotFoundException>(() => _service.GetBySlugAsync(draft.Slug, Ct));

        _authorization.CanManageAsync(draft).Returns(true);
        (await _service.GetBySlugAsync($" {draft.Slug.ToUpperInvariant()} ", Ct)).Value.Id.ShouldBe(draft.Id);
    }

    [Fact]
    public async Task Published_posts_are_visible_to_anyone()
    {
        var post = TestData.Post(status: PostStatus.Published);
        _posts.FindByIdAsync(post.Id, Arg.Any<CancellationToken>()).Returns(post);

        var result = await _service.GetByIdAsync(post.Id, Ct);

        result.Value.Title.ShouldBe(post.Title);
        result.Version.ShouldBe(post.Version);
        await _authorization.DidNotReceive().CanManageAsync(Arg.Any<Post>());
    }

    [Fact]
    public async Task Update_without_if_match_requires_a_precondition()
    {
        await Should.ThrowAsync<PreconditionRequiredException>(() => _service.UpdateAsync(Guid.NewGuid(), ValidRequest(), null, Ct));
    }

    [Fact]
    public async Task Update_with_a_stale_version_fails_the_precondition()
    {
        var post = ArrangeEditablePost(canManage: true);

        await Should.ThrowAsync<PreconditionFailedException>(() => _service.UpdateAsync(post.Id, ValidRequest(), post.Version + 1, Ct));
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_by_a_non_owner_of_a_published_post_is_forbidden()
    {
        var post = ArrangeEditablePost(canManage: false);

        await Should.ThrowAsync<ForbiddenException>(() => _service.UpdateAsync(post.Id, ValidRequest(), post.Version, Ct));
    }

    [Fact]
    public async Task Update_by_a_non_owner_of_a_draft_looks_like_not_found()
    {
        var post = ArrangeEditablePost(canManage: false, PostStatus.Draft);

        await Should.ThrowAsync<NotFoundException>(() => _service.UpdateAsync(post.Id, ValidRequest(), post.Version, Ct));
    }

    [Fact]
    public async Task Update_applies_changes_and_saves()
    {
        var post = ArrangeEditablePost(canManage: true);
        _posts.FindByIdAsync(post.Id, Arg.Any<CancellationToken>()).Returns(post);
        _clock.Advance(TimeSpan.FromHours(2));

        var request = new SavePostRequest("Updated title", TestData.ValidContent + " More.", "Custom excerpt", ["news"], PostStatus.Draft);
        var result = await _service.UpdateAsync(post.Id, request, post.Version, Ct);

        result.Value.Title.ShouldBe("Updated title");
        result.Value.Excerpt.ShouldBe("Custom excerpt");
        result.Value.Status.ShouldBe(PostStatus.Draft);
        result.Value.Tags.ShouldBe(["news"]);
        result.Value.UpdatedAt.ShouldBe(_clock.UtcNow);
        result.Value.Slug.ShouldBe(post.Slug);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_of_a_missing_post_is_not_found()
    {
        await Should.ThrowAsync<NotFoundException>(() => _service.UpdateAsync(Guid.NewGuid(), ValidRequest(), 1, Ct));
    }

    [Fact]
    public async Task Delete_soft_deletes_and_saves()
    {
        var post = ArrangeEditablePost(canManage: true);

        await _service.DeleteAsync(post.Id, Ct);

        post.IsDeleted.ShouldBeTrue();
        post.DeletedAt.ShouldBe(_clock.UtcNow);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_by_a_non_owner_is_forbidden()
    {
        var post = ArrangeEditablePost(canManage: false);

        await Should.ThrowAsync<ForbiddenException>(() => _service.DeleteAsync(post.Id, Ct));
        post.IsDeleted.ShouldBeFalse();
    }

    [Fact]
    public async Task Delete_of_a_missing_post_is_not_found()
    {
        await Should.ThrowAsync<NotFoundException>(() => _service.DeleteAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task Restore_brings_back_a_deleted_post()
    {
        var post = TestData.Post(AuthorId);
        post.Delete(_clock.UtcNow);
        _posts.FindDeletedForUpdateAsync(post.Id, Arg.Any<CancellationToken>()).Returns(post);
        _posts.FindByIdAsync(post.Id, Arg.Any<CancellationToken>()).Returns(post);
        _authorization.CanManageAsync(post).Returns(true);

        var result = await _service.RestoreAsync(post.Id, Ct);

        post.IsDeleted.ShouldBeFalse();
        result.Value.Id.ShouldBe(post.Id);
    }

    [Fact]
    public async Task Restore_of_an_unknown_post_is_not_found()
    {
        await Should.ThrowAsync<NotFoundException>(() => _service.RestoreAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task List_of_my_posts_requires_sign_in()
    {
        _currentUser.UserId.Returns((Guid?)null);

        await Should.ThrowAsync<UnauthorizedException>(() => _service.ListAsync(new PostListQuery { Author = "me" }, Ct));
    }

    [Fact]
    public async Task List_passes_normalized_criteria_and_builds_page_metadata()
    {
        _posts.ListAsync(Arg.Any<PostListCriteria>(), Arg.Any<CancellationToken>())
            .Returns(new PagedResult<PostSummaryDto>([], 19));

        var response = await _service.ListAsync(
            new PostListQuery { Page = 2, PageSize = 9, Search = "  ledger  ", Tag = "Payments", Sort = "title", Author = "me" },
            Ct);

        await _posts.Received(1).ListAsync(
            new PostListCriteria(2, 9, "ledger", "payments", PostSort.Title, AuthorId, IncludeDrafts: true),
            Arg.Any<CancellationToken>());
        response.TotalCount.ShouldBe(19);
        response.TotalPages.ShouldBe(3);
        response.Page.ShouldBe(2);
    }

    [Fact]
    public async Task List_of_published_posts_has_no_author_filter()
    {
        _posts.ListAsync(Arg.Any<PostListCriteria>(), Arg.Any<CancellationToken>())
            .Returns(new PagedResult<PostSummaryDto>([], 0));

        var response = await _service.ListAsync(new PostListQuery { Search = " " }, Ct);

        await _posts.Received(1).ListAsync(
            new PostListCriteria(1, PostListQuery.DefaultPageSize, null, null, PostSort.Newest, null, IncludeDrafts: false),
            Arg.Any<CancellationToken>());
        response.TotalPages.ShouldBe(0);
    }

    [Fact]
    public async Task List_rejects_invalid_queries()
    {
        await Should.ThrowAsync<ValidationException>(() => _service.ListAsync(new PostListQuery { PageSize = 500 }, Ct));
    }

    [Fact]
    public async Task Tags_come_from_the_repository()
    {
        IReadOnlyList<TagDto> tags = [new("payments", 3)];
        _tags.GetPublishedCountsAsync(Arg.Any<CancellationToken>()).Returns(tags);

        (await _service.GetTagsAsync(Ct)).ShouldBe(tags);
    }

    private Post ArrangeEditablePost(bool canManage, PostStatus status = PostStatus.Published)
    {
        var post = TestData.Post(AuthorId, status);
        _posts.FindForUpdateAsync(post.Id, Arg.Any<CancellationToken>()).Returns(post);
        _authorization.CanManageAsync(post).Returns(canManage);
        return post;
    }
}
