using BlogManager.Domain.Posts;

namespace BlogManager.UnitTests.Domain;

public sealed class SlugGeneratorTests
{
    [Theory]
    [InlineData("Hello, World!", "hello-world")]
    [InlineData("  Crème brûlée  recipes ", "creme-brulee-recipes")]
    [InlineData("C# & .NET 10", "c-net-10")]
    [InlineData("!!!", "post")]
    public void Titles_become_url_safe_slugs(string title, string expected)
    {
        SlugGenerator.FromTitle(title).ShouldBe(expected);
    }

    [Fact]
    public void Long_titles_are_truncated_without_a_trailing_hyphen()
    {
        var slug = SlugGenerator.FromTitle(string.Join(' ', Enumerable.Repeat("word", 40)));

        slug.Length.ShouldBeLessThanOrEqualTo(SlugGenerator.MaxLength);
        slug.ShouldNotEndWith("-");
    }

    [Fact]
    public void Unique_slug_is_returned_unchanged_when_free()
    {
        SlugGenerator.MakeUnique("hello", ["other"]).ShouldBe("hello");
    }

    [Fact]
    public void Taken_slugs_get_the_next_free_suffix()
    {
        SlugGenerator.MakeUnique("hello", ["hello", "hello-2", "hello-4"]).ShouldBe("hello-3");
    }
}
