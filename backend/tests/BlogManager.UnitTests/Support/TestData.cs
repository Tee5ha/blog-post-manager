using BlogManager.Domain.Posts;
using BlogManager.Domain.Users;

namespace BlogManager.UnitTests.Support;

internal static class TestData
{
    public const string ValidContent = "This post has more than enough characters to be valid.";

    public static Post Post(
        Guid? authorId = null,
        PostStatus status = PostStatus.Published,
        string title = "A valid title",
        DateTimeOffset? now = null,
        params string[] tags) =>
        BlogManager.Domain.Posts.Post.Create(
            authorId ?? Guid.NewGuid(),
            title,
            SlugGenerator.FromTitle(title),
            ValidContent,
            excerpt: null,
            status,
            [.. tags.Select(t => new Tag(t))],
            now ?? FixedClock.Start);

    public static User User(UserRole role = UserRole.User, string email = "reader@example.com") =>
        BlogManager.Domain.Users.User.Create(email, "Test Reader", "hashed-password", role, FixedClock.Start);
}
