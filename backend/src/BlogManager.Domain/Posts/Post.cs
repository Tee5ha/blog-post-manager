using BlogManager.Domain.Common;
using BlogManager.Domain.Users;

namespace BlogManager.Domain.Posts;

public sealed class Post
{
    public const int TitleMinLength = 3;
    public const int TitleMaxLength = 150;
    public const int ContentMinLength = 20;
    public const int ContentMaxLength = 50_000;
    public const int ExcerptMaxLength = 300;
    public const int MaxTags = 5;

    private readonly List<Tag> _tags = [];

    private Post()
    {
    }

    public Guid Id { get; private set; }

    public string Title { get; private set; } = null!;

    public string Slug { get; private set; } = null!;

    public string Content { get; private set; } = null!;

    public string Excerpt { get; private set; } = null!;

    public bool ExcerptIsGenerated { get; private set; }

    public PostStatus Status { get; private set; }

    public DateTimeOffset? PublishedAt { get; private set; }

    public Guid AuthorId { get; private set; }

    public User? Author { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedAt { get; private set; }

    public int ReadingTimeMinutes { get; private set; }

    public uint Version { get; private set; }

    public IReadOnlyCollection<Tag> Tags => _tags;

    public static Post Create(
        Guid authorId,
        string title,
        string slug,
        string content,
        string? excerpt,
        PostStatus status,
        IReadOnlyCollection<Tag> tags,
        DateTimeOffset now)
    {
        if (authorId == Guid.Empty)
        {
            throw new DomainException("authorId", "A post needs an author.");
        }

        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new DomainException("slug", "A post needs a slug.");
        }

        var post = new Post
        {
            Id = Guid.CreateVersion7(now),
            AuthorId = authorId,
            Slug = slug,
            CreatedAt = now,
        };
        post.Apply(title, content, excerpt, status, tags, now);
        return post;
    }

    public void Update(
        string title,
        string content,
        string? excerpt,
        PostStatus status,
        IReadOnlyCollection<Tag> tags,
        DateTimeOffset now)
    {
        EnsureNotDeleted();
        Apply(title, content, excerpt, status, tags, now);
    }

    public void Delete(DateTimeOffset now)
    {
        EnsureNotDeleted();
        IsDeleted = true;
        DeletedAt = now;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            throw new DomainException("id", "Only a deleted post can be restored.");
        }

        IsDeleted = false;
        DeletedAt = null;
        UpdatedAt = now;
    }

    public bool IsAuthoredBy(Guid userId) => AuthorId == userId;

    private void Apply(
        string title,
        string content,
        string? excerpt,
        PostStatus status,
        IReadOnlyCollection<Tag> tags,
        DateTimeOffset now)
    {
        if (!Enum.IsDefined(status))
        {
            throw new DomainException("status", "Status must be draft or published.");
        }

        var distinctTags = tags.DistinctBy(t => t.Name).ToList();
        if (distinctTags.Count > MaxTags)
        {
            throw new DomainException("tags", $"A post can have at most {MaxTags} tags.");
        }

        Title = Guard.Length(title, "title", TitleMinLength, TitleMaxLength);
        Content = Guard.Length(content, "content", ContentMinLength, ContentMaxLength);

        var trimmedExcerpt = excerpt?.Trim();
        if (string.IsNullOrEmpty(trimmedExcerpt))
        {
            Excerpt = MarkdownText.Excerpt(Content, ExcerptMaxLength);
            ExcerptIsGenerated = true;
        }
        else
        {
            Excerpt = Guard.Length(trimmedExcerpt, "excerpt", 1, ExcerptMaxLength);
            ExcerptIsGenerated = false;
        }

        Status = status;
        if (status == PostStatus.Published && PublishedAt is null)
        {
            PublishedAt = now;
        }

        _tags.RemoveAll(existing => !distinctTags.Exists(t => t.Name == existing.Name));
        foreach (var tag in distinctTags.Where(t => !_tags.Exists(existing => existing.Name == t.Name)))
        {
            _tags.Add(tag);
        }

        ReadingTimeMinutes = MarkdownText.ReadingTimeMinutes(Content);
        UpdatedAt = now;
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new DomainException("id", "A deleted post cannot be changed.");
        }
    }
}
