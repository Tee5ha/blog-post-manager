using BlogManager.Domain.Common;

namespace BlogManager.Domain.Reading;

public sealed class PostNote
{
    public const int BodyMaxLength = 5_000;

    private PostNote()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid PostId { get; private set; }

    public string Body { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static PostNote Create(Guid userId, Guid postId, string body, DateTimeOffset now)
    {
        ReadingGuard.Ids(userId, postId);
        var note = new PostNote { Id = Guid.CreateVersion7(now), UserId = userId, PostId = postId, CreatedAt = now };
        note.Edit(body, now);
        return note;
    }

    public void Edit(string body, DateTimeOffset now)
    {
        Body = Guard.Length(body, "body", 1, BodyMaxLength);
        UpdatedAt = now;
    }
}
