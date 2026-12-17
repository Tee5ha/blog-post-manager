using BlogManager.Domain.Posts;

namespace BlogManager.Application.Posts;

public sealed record SavePostRequest(
    string? Title,
    string? Content,
    string? Excerpt,
    IReadOnlyList<string>? Tags,
    PostStatus? Status);

public sealed class PostListQuery
{
    public const int DefaultPageSize = 9;
    public const int MaxPageSize = 50;

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = DefaultPageSize;

    public string? Search { get; init; }

    public string? Tag { get; init; }

    public string Sort { get; init; } = PostSortNames.Newest;

    public string? Author { get; init; }

    public Guid? AuthorId { get; init; }
}

public static class PostSortNames
{
    public const string Newest = "newest";
    public const string Oldest = "oldest";
    public const string Title = "title";

    public static readonly IReadOnlyList<string> All = [Newest, Oldest, Title];
}

public enum PostSort
{
    Newest,
    Oldest,
    Title,
}

public sealed record AuthorDto(Guid Id, string DisplayName);

public sealed record PostSummaryDto(
    Guid Id,
    string Title,
    string Slug,
    string Excerpt,
    IReadOnlyList<string> Tags,
    PostStatus Status,
    AuthorDto Author,
    DateTimeOffset? PublishedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int ReadingTimeMinutes);

public sealed record PostDto(
    Guid Id,
    string Title,
    string Slug,
    string Excerpt,
    bool ExcerptIsGenerated,
    string Content,
    IReadOnlyList<string> Tags,
    PostStatus Status,
    AuthorDto Author,
    DateTimeOffset? PublishedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int ReadingTimeMinutes);

public sealed record TagDto(string Name, int PostCount);

public sealed record PostListCriteria(
    int Page,
    int PageSize,
    string? Search,
    string? Tag,
    PostSort Sort,
    Guid? AuthorId,
    bool IncludeDrafts);
