using BlogManager.Application.Posts;
using BlogManager.Domain.Posts;
using Microsoft.EntityFrameworkCore;

namespace BlogManager.Infrastructure.Persistence.Repositories;

internal sealed class TagRepository(AppDbContext db) : ITagRepository
{
    public async Task<IReadOnlyList<Tag>> GetOrCreateAsync(IReadOnlyCollection<string> names, CancellationToken cancellationToken)
    {
        var existing = await db.Tags.Where(t => names.Contains(t.Name)).ToListAsync(cancellationToken);
        var created = names
            .Where(name => !existing.Exists(t => t.Name == name))
            .Select(name => new Tag(name))
            .ToList();

        db.Tags.AddRange(created);
        return [.. existing, .. created];
    }

    public async Task<IReadOnlyList<TagDto>> GetPublishedCountsAsync(CancellationToken cancellationToken)
    {
        var rows = await db.Tags.AsNoTracking()
            .Select(t => new { t.Name, PostCount = t.Posts.Count(p => p.Status == PostStatus.Published) })
            .Where(t => t.PostCount > 0)
            .OrderByDescending(t => t.PostCount)
            .ThenBy(t => t.Name)
            .ToListAsync(cancellationToken);

        return [.. rows.Select(t => new TagDto(t.Name, t.PostCount))];
    }
}
