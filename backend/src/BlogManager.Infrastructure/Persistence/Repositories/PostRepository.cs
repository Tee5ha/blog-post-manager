using BlogManager.Application.Common;
using BlogManager.Application.Posts;
using BlogManager.Domain.Posts;
using Microsoft.EntityFrameworkCore;

namespace BlogManager.Infrastructure.Persistence.Repositories;

internal sealed class PostRepository(AppDbContext db) : IPostRepository
{
    public Task<Post?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        WithDetails(db.Posts.AsNoTracking()).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Post?> FindBySlugAsync(string slug, CancellationToken cancellationToken) =>
        WithDetails(db.Posts.AsNoTracking()).FirstOrDefaultAsync(p => p.Slug == slug, cancellationToken);

    public Task<Post?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        WithDetails(db.Posts).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Post?> FindDeletedForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        WithDetails(db.Posts.IgnoreQueryFilters()).FirstOrDefaultAsync(p => p.Id == id && p.IsDeleted, cancellationToken);

    public async Task<PagedResult<PostSummaryDto>> ListAsync(PostListCriteria criteria, CancellationToken cancellationToken)
    {
        var query = db.Posts.AsNoTracking();

        query = criteria.AuthorId is { } authorId
            ? query.Where(p => p.AuthorId == authorId)
            : query.Where(p => p.Status == PostStatus.Published);

        if (criteria.Search is { } search)
        {
            var pattern = $"%{EscapeLikePattern(search)}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.Title, pattern, @"\")
                || EF.Functions.ILike(p.Excerpt, pattern, @"\")
                || EF.Functions.ILike(p.Content, pattern, @"\"));
        }

        if (criteria.Tag is { } tag)
        {
            query = query.Where(p => p.Tags.Any(t => t.Name == tag));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var ordered = criteria.Sort switch
        {
            PostSort.Oldest => query.OrderBy(p => p.PublishedAt ?? p.CreatedAt).ThenBy(p => p.Id),
            PostSort.Title => query.OrderBy(p => p.Title).ThenBy(p => p.Id),
            _ => query.OrderByDescending(p => p.PublishedAt ?? p.CreatedAt).ThenByDescending(p => p.Id),
        };

        var items = await ordered
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .Select(p => new PostSummaryDto(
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
                p.ReadingTimeMinutes))
            .ToListAsync(cancellationToken);

        return new PagedResult<PostSummaryDto>(items, totalCount);
    }

    public async Task<IReadOnlyList<string>> GetSlugsStartingWithAsync(string baseSlug, CancellationToken cancellationToken) =>
        await db.Posts.IgnoreQueryFilters()
            .Where(p => p.Slug == baseSlug || p.Slug.StartsWith(baseSlug + "-"))
            .Select(p => p.Slug)
            .ToListAsync(cancellationToken);

    public void Add(Post post) => db.Posts.Add(post);

    internal static string EscapeLikePattern(string value) =>
        value.Replace(@"\", @"\\", StringComparison.Ordinal)
            .Replace("%", @"\%", StringComparison.Ordinal)
            .Replace("_", @"\_", StringComparison.Ordinal);

    private static IQueryable<Post> WithDetails(IQueryable<Post> query) =>
        query.Include(p => p.Author).Include(p => p.Tags);
}
