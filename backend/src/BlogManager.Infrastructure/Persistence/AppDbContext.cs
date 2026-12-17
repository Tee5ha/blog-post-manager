using BlogManager.Application.Common;
using BlogManager.Domain.Posts;
using BlogManager.Domain.Reading;
using BlogManager.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BlogManager.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Post> Posts => Set<Post>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<User> Users => Set<User>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Bookmark> Bookmarks => Set<Bookmark>();

    public DbSet<PostNote> PostNotes => Set<PostNote>();

    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PreconditionFailedException();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && DatabaseErrors.Translate(pg) is { } translated)
        {
            throw translated;
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
