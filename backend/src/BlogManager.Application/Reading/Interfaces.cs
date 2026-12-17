using BlogManager.Application.Common;
using BlogManager.Domain.Reading;

namespace BlogManager.Application.Reading;

public interface IReadingService
{
    Task<ReadingStateDto> GetStateAsync(Guid postId, CancellationToken cancellationToken);

    Task AddBookmarkAsync(Guid postId, CancellationToken cancellationToken);

    Task RemoveBookmarkAsync(Guid postId, CancellationToken cancellationToken);

    Task<PagedResponse<BookmarkDto>> ListBookmarksAsync(LibraryQuery query, CancellationToken cancellationToken);

    Task<NoteDto> SaveNoteAsync(Guid postId, SaveNoteRequest request, CancellationToken cancellationToken);

    Task DeleteNoteAsync(Guid postId, CancellationToken cancellationToken);

    Task<PagedResponse<NotedPostDto>> ListNotesAsync(LibraryQuery query, CancellationToken cancellationToken);
}

public interface IReadingRepository
{
    Task<Bookmark?> FindBookmarkAsync(Guid userId, Guid postId, CancellationToken cancellationToken);

    Task<PostNote?> FindNoteAsync(Guid userId, Guid postId, CancellationToken cancellationToken);

    Task<PagedResult<BookmarkDto>> ListBookmarksAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken);

    Task<PagedResult<NotedPostDto>> ListNotesAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken);

    Task AddBookmarkAsync(Bookmark bookmark, CancellationToken cancellationToken);

    Task<PostNote> UpsertNoteAsync(PostNote note, CancellationToken cancellationToken);

    void Remove(Bookmark bookmark);

    void Remove(PostNote note);
}
