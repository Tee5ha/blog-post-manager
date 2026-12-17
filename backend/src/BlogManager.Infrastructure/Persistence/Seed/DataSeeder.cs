using BlogManager.Application.Auth;
using BlogManager.Application.Common;
using BlogManager.Domain.Posts;
using BlogManager.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BlogManager.Infrastructure.Persistence.Seed;

public sealed partial class DataSeeder(
    AppDbContext db,
    IPasswordHasher passwordHasher,
    IClock clock,
    ILogger<DataSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var users = await SeedUsersAsync(now, cancellationToken);
        var created = await SeedPostsAsync(users, now, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        LogSeeded(created);
    }

    private async Task<Dictionary<string, User>> SeedUsersAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var emails = SeedUsers.All.Select(u => u.Email).ToList();
        var users = await db.Users.Where(u => emails.Contains(u.Email)).ToDictionaryAsync(u => u.Email, cancellationToken);

        foreach (var (email, displayName, password, role, bio) in SeedUsers.All.Where(u => !users.ContainsKey(u.Email)))
        {
            var user = User.Create(email, displayName, passwordHasher.Hash(password), role, now.AddDays(-60));
            user.UpdateProfile(displayName, bio);
            db.Users.Add(user);
            users[email] = user;
        }

        return users;
    }

    private async Task<int> SeedPostsAsync(Dictionary<string, User> users, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var existingSlugs = await db.Posts.IgnoreQueryFilters().Select(p => p.Slug).ToListAsync(cancellationToken);
        var tagNames = SeedPosts.All.SelectMany(p => p.Tags).Distinct(StringComparer.Ordinal).ToList();
        var tags = await db.Tags.Where(t => tagNames.Contains(t.Name)).ToDictionaryAsync(t => t.Name, cancellationToken);

        var created = 0;
        foreach (var seed in SeedPosts.All)
        {
            var slug = SlugGenerator.FromTitle(seed.Title);
            if (existingSlugs.Contains(slug))
            {
                continue;
            }

            var postTags = seed.Tags.Select(name => tags.TryGetValue(name, out var tag) ? tag : tags[name] = new Tag(name)).ToList();
            var post = Post.Create(
                users[seed.AuthorEmail].Id,
                seed.Title,
                slug,
                seed.Content,
                excerpt: null,
                seed.Status,
                postTags,
                now.AddDays(-seed.DaysAgo).AddHours(-seed.DaysAgo % 7));

            db.Posts.Add(post);
            created++;
        }

        return created;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Seed data applied ({PostCount} new posts)")]
    private partial void LogSeeded(int postCount);
}
