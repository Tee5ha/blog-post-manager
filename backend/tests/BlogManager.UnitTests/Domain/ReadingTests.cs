using BlogManager.Domain.Common;
using BlogManager.Domain.Reading;
using BlogManager.UnitTests.Support;

namespace BlogManager.UnitTests.Domain;

public sealed class ReadingTests
{
    [Fact]
    public void Bookmark_needs_a_reader_and_a_post()
    {
        Should.Throw<DomainException>(() => Bookmark.Create(Guid.Empty, Guid.NewGuid(), FixedClock.Start)).Field.ShouldBe("userId");
        Should.Throw<DomainException>(() => Bookmark.Create(Guid.NewGuid(), Guid.Empty, FixedClock.Start)).Field.ShouldBe("postId");
    }

    [Fact]
    public void Note_body_is_trimmed_and_bounded()
    {
        var note = PostNote.Create(Guid.NewGuid(), Guid.NewGuid(), "  kept  ", FixedClock.Start);
        note.Body.ShouldBe("kept");

        Should.Throw<DomainException>(() => note.Edit(" ", FixedClock.Start)).Field.ShouldBe("body");
        Should.Throw<DomainException>(() => note.Edit(new string('x', PostNote.BodyMaxLength + 1), FixedClock.Start));
    }
}
