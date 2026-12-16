using BlogManager.Application.Common;
using BlogManager.Application.Posts;
using BlogManager.Domain.Posts;
using BlogManager.Domain.Reading;
using FluentValidation;

namespace BlogManager.Application.Reading;

internal sealed class ReadingService(
    IReadingRepository reading,
    IPostRepository posts,
    IPostAuthorization authorization,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock,
    IValidator<SaveNoteRequest> noteValidator,
    IValidator<LibraryQuery> queryValidator) : IReadingService
{
    public async Task<ReadingStateDto> GetStateAsync(Guid postId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        await EnsureVisibleAsync(postId, cancellationToken);

        var bookmark = await reading.FindBookmarkAsync(userId, postId, cancellationToken);
        var note = await reading.FindNoteAsync(userId, postId, cancellationToken);
        return new ReadingStateDto(bookmark is not null, bookmark?.CreatedAt, note is null ? null : ToDto(note));
    }

    public async Task AddBookmarkAsync(Guid postId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        await EnsureVisibleAsync(postId, cancellationToken);

        if (await reading.FindBookmarkAsync(userId, postId, cancellationToken) is not null)
        {
            return;
        }

        reading.Add(Bookmark.Create(userId, postId, clock.UtcNow));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveBookmarkAsync(Guid postId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        if (await reading.FindBookmarkAsync(userId, postId, cancellationToken) is { } bookmark)
        {
            reading.Remove(bookmark);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<PagedResponse<BookmarkDto>> ListBookmarksAsync(LibraryQuery query, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        await queryValidator.ValidateAndThrowAsync(query, cancellationToken);

        var result = await reading.ListBookmarksAsync(userId, query.Page, query.PageSize, cancellationToken);
        return PagedResponse.Create(result.Items, query.Page, query.PageSize, result.TotalCount);
    }

    public async Task<NoteDto> SaveNoteAsync(Guid postId, SaveNoteRequest request, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        await noteValidator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsureVisibleAsync(postId, cancellationToken);

        var note = await reading.FindNoteAsync(userId, postId, cancellationToken);
        if (note is null)
        {
            note = PostNote.Create(userId, postId, request.Body!, clock.UtcNow);
            reading.Add(note);
        }
        else
        {
            note.Edit(request.Body!, clock.UtcNow);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToDto(note);
    }

    public async Task DeleteNoteAsync(Guid postId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        if (await reading.FindNoteAsync(userId, postId, cancellationToken) is { } note)
        {
            reading.Remove(note);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<PagedResponse<NotedPostDto>> ListNotesAsync(LibraryQuery query, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        await queryValidator.ValidateAndThrowAsync(query, cancellationToken);

        var result = await reading.ListNotesAsync(userId, query.Page, query.PageSize, cancellationToken);
        return PagedResponse.Create(result.Items, query.Page, query.PageSize, result.TotalCount);
    }

    internal static NoteDto ToDto(PostNote note) => new(note.PostId, note.Body, note.CreatedAt, note.UpdatedAt);

    private Guid RequireUser() => currentUser.UserId ?? throw new UnauthorizedException("Sign in to use your reading list.");

    private async Task EnsureVisibleAsync(Guid postId, CancellationToken cancellationToken)
    {
        var post = await posts.FindByIdAsync(postId, cancellationToken);
        if (post is null || (post.Status == PostStatus.Draft && !await authorization.CanManageAsync(post)))
        {
            throw new NotFoundException("Post not found.");
        }
    }
}
