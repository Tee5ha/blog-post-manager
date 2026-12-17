using BlogManager.Application.Posts;

namespace BlogManager.Application.Reading;

public sealed record SaveNoteRequest(string? Body);

public sealed record NoteDto(Guid PostId, string Body, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record ReadingStateDto(bool IsBookmarked, DateTimeOffset? BookmarkedAt, NoteDto? Note);

public sealed record BookmarkDto(PostSummaryDto Post, DateTimeOffset SavedAt, bool HasNote);

public sealed record NotedPostDto(PostSummaryDto Post, NoteDto Note, bool IsBookmarked);

public sealed class LibraryQuery
{
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 50;

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = DefaultPageSize;
}
