using BlogManager.Application.Common;
using BlogManager.Application.Posts;
using BlogManager.Application.Reading;
using BlogManager.Domain.Reading;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BlogManager.Infrastructure.Persistence.Repositories;

internal sealed class ReadingRepository(AppDbContext db) : IReadingRepository
{
    public Task<Bookmark?> FindBookmarkAsync(Guid userId, Guid postId, CancellationToken cancellationToken) =>
        db.Bookmarks.FirstOrDefaultAsync(b => b.UserId == userId && b.PostId == postId, cancellationToken);

    public Task<PostNote?> FindNoteAsync(Guid userId, Guid postId, CancellationToken cancellationToken) =>
        db.PostNotes.FirstOrDefaultAsync(n => n.UserId == userId && n.PostId == postId, cancellationToken);

    public async Task<PagedResult<BookmarkDto>> ListBookmarksAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var visible = PostSummaries.VisibleTo(db.Posts, userId);
        var bookmarks = db.Bookmarks.AsNoTracking()
            .Where(b => b.UserId == userId && visible.Any(p => p.Id == b.PostId));

        var totalCount = await bookmarks.CountAsync(cancellationToken);
        var rows = await bookmarks
            .OrderByDescending(b => b.CreatedAt).ThenByDescending(b => b.PostId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new
            {
                b.PostId,
                b.CreatedAt,
                HasNote = db.PostNotes.Any(n => n.UserId == userId && n.PostId == b.PostId),
            })
            .ToListAsync(cancellationToken);

        var summaries = await SummariesAsync(rows.Select(r => r.PostId), cancellationToken);
        var items = rows
            .Where(r => summaries.ContainsKey(r.PostId))
            .Select(r => new BookmarkDto(summaries[r.PostId], r.CreatedAt, r.HasNote))
            .ToList();

        return new PagedResult<BookmarkDto>(items, totalCount);
    }

    public async Task<PagedResult<NotedPostDto>> ListNotesAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var visible = PostSummaries.VisibleTo(db.Posts, userId);
        var notes = db.PostNotes.AsNoTracking()
            .Where(n => n.UserId == userId && visible.Any(p => p.Id == n.PostId));

        var totalCount = await notes.CountAsync(cancellationToken);
        var rows = await notes
            .OrderByDescending(n => n.UpdatedAt).ThenByDescending(n => n.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new
            {
                Note = n,
                IsBookmarked = db.Bookmarks.Any(b => b.UserId == userId && b.PostId == n.PostId),
            })
            .ToListAsync(cancellationToken);

        var summaries = await SummariesAsync(rows.Select(r => r.Note.PostId), cancellationToken);
        var items = rows
            .Where(r => summaries.ContainsKey(r.Note.PostId))
            .Select(r => new NotedPostDto(
                summaries[r.Note.PostId],
                new NoteDto(r.Note.PostId, r.Note.Body, r.Note.CreatedAt, r.Note.UpdatedAt),
                r.IsBookmarked))
            .ToList();

        return new PagedResult<NotedPostDto>(items, totalCount);
    }

    public Task AddBookmarkAsync(Bookmark bookmark, CancellationToken cancellationToken) =>
        TranslateErrorsAsync(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO bookmarks (user_id, post_id, created_at)
            VALUES ({bookmark.UserId}, {bookmark.PostId}, {bookmark.CreatedAt})
            ON CONFLICT (user_id, post_id) DO NOTHING
            """,
            cancellationToken));

    public async Task<PostNote> UpsertNoteAsync(PostNote note, CancellationToken cancellationToken)
    {
        var stored = await TranslateErrorsAsync(() => db.PostNotes
            .FromSqlInterpolated(
                $"""
                INSERT INTO post_notes (id, user_id, post_id, body, created_at, updated_at)
                VALUES ({note.Id}, {note.UserId}, {note.PostId}, {note.Body}, {note.CreatedAt}, {note.UpdatedAt})
                ON CONFLICT (user_id, post_id)
                DO UPDATE SET body = EXCLUDED.body, updated_at = EXCLUDED.updated_at
                RETURNING *
                """)
            .AsNoTracking()
            .ToListAsync(cancellationToken));
        return stored[0];
    }

    public void Remove(Bookmark bookmark) => db.Bookmarks.Remove(bookmark);

    public void Remove(PostNote note) => db.PostNotes.Remove(note);

    private static async Task<T> TranslateErrorsAsync<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (PostgresException ex) when (DatabaseErrors.Translate(ex) is { } translated)
        {
            throw translated;
        }
    }

    private async Task<Dictionary<Guid, PostSummaryDto>> SummariesAsync(IEnumerable<Guid> postIds, CancellationToken cancellationToken)
    {
        var ids = postIds.ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        return await PostSummaries.Project(db.Posts.AsNoTracking().Where(p => ids.Contains(p.Id)))
            .ToDictionaryAsync(s => s.Id, cancellationToken);
    }
}
