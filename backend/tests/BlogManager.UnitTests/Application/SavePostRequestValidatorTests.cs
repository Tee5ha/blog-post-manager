using BlogManager.Application.Posts;
using BlogManager.Domain.Posts;
using BlogManager.UnitTests.Support;

namespace BlogManager.UnitTests.Application;

public sealed class SavePostRequestValidatorTests
{
    private readonly SavePostRequestValidator _validator = new();

    private static SavePostRequest Valid() => new("Valid title", TestData.ValidContent, null, ["news"], PostStatus.Draft);

    private IEnumerable<string> ErrorsFor(SavePostRequest request) =>
        _validator.Validate(request).Errors.Select(e => e.PropertyName);

    [Fact]
    public void A_complete_request_is_valid()
    {
        _validator.Validate(Valid()).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(150, true)]
    [InlineData(151, false)]
    public void Title_length_boundaries(int length, bool valid)
    {
        ErrorsFor(Valid() with { Title = new string('t', length) }).Contains("Title").ShouldBe(!valid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ab    ")]
    public void Blank_or_padded_short_titles_are_invalid(string? title)
    {
        ErrorsFor(Valid() with { Title = title }).ShouldContain("Title");
    }

    [Theory]
    [InlineData(19, false)]
    [InlineData(20, true)]
    [InlineData(50_000, true)]
    [InlineData(50_001, false)]
    public void Content_length_boundaries(int length, bool valid)
    {
        ErrorsFor(Valid() with { Content = new string('c', length) }).Contains("Content").ShouldBe(!valid);
    }

    [Theory]
    [InlineData(300, true)]
    [InlineData(301, false)]
    public void Excerpt_length_boundaries(int length, bool valid)
    {
        ErrorsFor(Valid() with { Excerpt = new string('e', length) }).Contains("Excerpt").ShouldBe(!valid);
    }

    [Fact]
    public void Five_distinct_tags_are_allowed_and_duplicates_do_not_count()
    {
        ErrorsFor(Valid() with { Tags = ["aa", "bb", "cc", "dd", "ee", "EE"] }).ShouldNotContain("Tags");
    }

    [Fact]
    public void Six_distinct_tags_are_rejected()
    {
        ErrorsFor(Valid() with { Tags = ["aa", "bb", "cc", "dd", "ee", "ff"] }).ShouldContain("Tags");
    }

    [Fact]
    public void Malformed_tags_are_rejected_by_index()
    {
        ErrorsFor(Valid() with { Tags = ["fine", "not fine"] }).ShouldContain("Tags[1]");
    }

    [Fact]
    public void Status_is_required_and_must_be_known()
    {
        ErrorsFor(Valid() with { Status = null }).ShouldContain("Status");
        ErrorsFor(Valid() with { Status = (PostStatus)7 }).ShouldContain("Status");
    }
}
