using BlogManager.Domain.Posts;

namespace BlogManager.Application.Posts;

internal static class PostMapper
{
    public static PostDto ToDetail(Post post) => new(
        post.Id,
        post.Title,
        post.Slug,
        post.Excerpt,
        post.ExcerptIsGenerated,
        post.Content,
        TagNames(post),
        post.Status,
        ToAuthor(post),
        post.PublishedAt,
        post.CreatedAt,
        post.UpdatedAt,
        post.ReadingTimeMinutes);

    private static AuthorDto ToAuthor(Post post) =>
        new(post.AuthorId, post.Author?.DisplayName ?? "Unknown author");

    private static string[] TagNames(Post post) =>
        [.. post.Tags.Select(t => t.Name).Order(StringComparer.Ordinal)];
}
