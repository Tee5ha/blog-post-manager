using BlogManager.Domain.Common;
using BlogManager.Domain.Posts;
using BlogManager.UnitTests.Support;

namespace BlogManager.UnitTests.Domain;

public sealed class PostTests
{
    [Fact]
    public void Create_trims_fields_and_generates_excerpt_when_none_given()
    {
        var post = Post.Create(Guid.NewGuid(), "  Spaced title  ", "spaced-title", $"  {TestData.ValidContent}  ", "   ", PostStatus.Draft, [], FixedClock.Start);

        post.Title.ShouldBe("Spaced title");
        post.Content.ShouldBe(TestData.ValidContent);
        post.Excerpt.ShouldBe(TestData.ValidContent);
        post.ExcerptIsGenerated.ShouldBeTrue();
        post.CreatedAt.ShouldBe(FixedClock.Start);
        post.UpdatedAt.ShouldBe(FixedClock.Start);
        post.ReadingTimeMinutes.ShouldBe(1);
    }

    [Fact]
    public void Create_keeps_a_custom_excerpt()
    {
        var post = Post.Create(Guid.NewGuid(), "Title", "title", TestData.ValidContent, " Custom summary ", PostStatus.Draft, [], FixedClock.Start);

        post.Excerpt.ShouldBe("Custom summary");
        post.ExcerptIsGenerated.ShouldBeFalse();
    }

    [Fact]
    public void Publishing_sets_published_at_only_the_first_time()
    {
        var post = TestData.Post(status: PostStatus.Published);
        var later = FixedClock.Start.AddDays(3);

        post.Update(post.Title, post.Content, null, PostStatus.Draft, [], later);
        post.Update(post.Title, post.Content, null, PostStatus.Published, [], later.AddDays(1));

        post.PublishedAt.ShouldBe(FixedClock.Start);
        post.UpdatedAt.ShouldBe(later.AddDays(1));
    }

    [Fact]
    public void Drafts_have_no_published_date()
    {
        TestData.Post(status: PostStatus.Draft).PublishedAt.ShouldBeNull();
    }

    [Fact]
    public void Duplicate_tags_are_collapsed()
    {
        var post = TestData.Post(tags: ["fintech", "fintech", "api"]);

        post.Tags.Select(t => t.Name).ShouldBe(["fintech", "api"], ignoreOrder: true);
    }

    [Fact]
    public void More_than_five_tags_are_rejected()
    {
        var ex = Should.Throw<DomainException>(() => TestData.Post(tags: ["aa", "bb", "cc", "dd", "ee", "ff"]));

        ex.Field.ShouldBe("tags");
    }

    [Fact]
    public void Update_replaces_tags()
    {
        var post = TestData.Post(tags: ["old", "kept"]);

        post.Update(post.Title, post.Content, null, post.Status, [new Tag("kept"), new Tag("new")], FixedClock.Start);

        post.Tags.Select(t => t.Name).ShouldBe(["kept", "new"], ignoreOrder: true);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("   ")]
    public void Invalid_title_is_rejected(string title)
    {
        var ex = Should.Throw<DomainException>(() => TestData.Post(title: title));

        ex.Field.ShouldBe("title");
    }

    [Fact]
    public void Too_short_content_is_rejected()
    {
        var ex = Should.Throw<DomainException>(() =>
            Post.Create(Guid.NewGuid(), "Title", "title", "too short", null, PostStatus.Draft, [], FixedClock.Start));

        ex.Field.ShouldBe("content");
    }

    [Fact]
    public void A_post_needs_an_author_and_a_slug()
    {
        Should.Throw<DomainException>(() => Post.Create(Guid.Empty, "Title", "title", TestData.ValidContent, null, PostStatus.Draft, [], FixedClock.Start));
        Should.Throw<DomainException>(() => Post.Create(Guid.NewGuid(), "Title", " ", TestData.ValidContent, null, PostStatus.Draft, [], FixedClock.Start));
    }

    [Fact]
    public void Unknown_status_is_rejected()
    {
        Should.Throw<DomainException>(() => TestData.Post(status: (PostStatus)42)).Field.ShouldBe("status");
    }

    [Fact]
    public void Delete_and_restore_round_trip()
    {
        var post = TestData.Post();
        var deletedAt = FixedClock.Start.AddHours(1);

        post.Delete(deletedAt);
        post.IsDeleted.ShouldBeTrue();
        post.DeletedAt.ShouldBe(deletedAt);

        post.Restore(deletedAt.AddMinutes(1));
        post.IsDeleted.ShouldBeFalse();
        post.DeletedAt.ShouldBeNull();
    }

    [Fact]
    public void Deleted_posts_cannot_be_edited_or_deleted_again()
    {
        var post = TestData.Post();
        post.Delete(FixedClock.Start);

        Should.Throw<DomainException>(() => post.Update(post.Title, post.Content, null, post.Status, [], FixedClock.Start));
        Should.Throw<DomainException>(() => post.Delete(FixedClock.Start));
    }

    [Fact]
    public void Restoring_a_live_post_is_rejected()
    {
        Should.Throw<DomainException>(() => TestData.Post().Restore(FixedClock.Start));
    }

    [Fact]
    public void Authorship_is_checked_by_id()
    {
        var authorId = Guid.NewGuid();
        var post = TestData.Post(authorId);

        post.IsAuthoredBy(authorId).ShouldBeTrue();
        post.IsAuthoredBy(Guid.NewGuid()).ShouldBeFalse();
    }
}
