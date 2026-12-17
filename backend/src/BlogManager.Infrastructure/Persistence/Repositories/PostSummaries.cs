using BlogManager.Application.Posts;
using BlogManager.Domain.Posts;

namespace BlogManager.Infrastructure.Persistence.Repositories;

internal static class PostSummaries
{
    public static IQueryable<PostSummaryDto> Project(IQueryable<Post> posts) =>
        posts.Select(p => new PostSummaryDto(
            p.Id,
            p.Title,
            p.Slug,
            p.Excerpt,
            p.Tags.OrderBy(t => t.Name).Select(t => t.Name).ToList(),
            p.Status,
            new AuthorDto(p.AuthorId, p.Author!.DisplayName),
            p.PublishedAt,
            p.CreatedAt,
            p.UpdatedAt,
            p.ReadingTimeMinutes));

    public static IQueryable<Post> VisibleTo(IQueryable<Post> posts, Guid userId) =>
        posts.Where(p => p.Status == PostStatus.Published || p.AuthorId == userId);
}
