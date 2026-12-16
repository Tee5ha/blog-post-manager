using BlogManager.Domain.Common;

namespace BlogManager.Domain.Reading;

public sealed class Bookmark
{
    private Bookmark()
    {
    }

    public Guid UserId { get; private set; }

    public Guid PostId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Bookmark Create(Guid userId, Guid postId, DateTimeOffset now)
    {
        ReadingGuard.Ids(userId, postId);
        return new Bookmark { UserId = userId, PostId = postId, CreatedAt = now };
    }
}
