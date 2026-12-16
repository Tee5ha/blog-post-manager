using BlogManager.Domain.Common;
using BlogManager.Domain.Posts;

namespace BlogManager.UnitTests.Domain;

public sealed class TagTests
{
    [Theory]
    [InlineData("  FinTech ", "fintech")]
    [InlineData("open-banking", "open-banking")]
    [InlineData("web3", "web3")]
    public void Valid_names_are_normalized(string input, string expected)
    {
        new Tag(input).Name.ShouldBe(expected);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("this-tag-name-is-far-too-long-ok")]
    [InlineData("two words")]
    [InlineData("-leading")]
    [InlineData("trailing-")]
    [InlineData("double--hyphen")]
    [InlineData("emoji✨")]
    public void Invalid_names_are_rejected(string input)
    {
        Should.Throw<DomainException>(() => new Tag(input)).Field.ShouldBe("tags");
    }

    [Fact]
    public void Boundary_lengths_are_accepted()
    {
        Tag.IsValid("ab").ShouldBeTrue();
        Tag.IsValid(new string('a', 30)).ShouldBeTrue();
        Tag.IsValid(new string('a', 31)).ShouldBeFalse();
    }
}
