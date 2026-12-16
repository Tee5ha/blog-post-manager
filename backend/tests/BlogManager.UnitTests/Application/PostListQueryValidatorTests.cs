using BlogManager.Application.Posts;

namespace BlogManager.UnitTests.Application;

public sealed class PostListQueryValidatorTests
{
    private readonly PostListQueryValidator _validator = new();

    private bool IsValid(PostListQuery query) => _validator.Validate(query).IsValid;

    [Fact]
    public void Defaults_are_valid()
    {
        IsValid(new PostListQuery()).ShouldBeTrue();
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void Page_starts_at_one(int page, bool valid)
    {
        IsValid(new PostListQuery { Page = page }).ShouldBe(valid);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void Page_size_boundaries(int pageSize, bool valid)
    {
        IsValid(new PostListQuery { PageSize = pageSize }).ShouldBe(valid);
    }

    [Theory]
    [InlineData("newest", true)]
    [InlineData("oldest", true)]
    [InlineData("title", true)]
    [InlineData("popular", false)]
    public void Sort_must_be_known(string sort, bool valid)
    {
        IsValid(new PostListQuery { Sort = sort }).ShouldBe(valid);
    }

    [Fact]
    public void Author_filter_only_accepts_me()
    {
        IsValid(new PostListQuery { Author = "me" }).ShouldBeTrue();
        IsValid(new PostListQuery { Author = "someone" }).ShouldBeFalse();
    }

    [Fact]
    public void Search_and_tag_are_bounded()
    {
        IsValid(new PostListQuery { Search = new string('s', 100) }).ShouldBeTrue();
        IsValid(new PostListQuery { Search = new string('s', 101) }).ShouldBeFalse();
        IsValid(new PostListQuery { Tag = "not a tag" }).ShouldBeFalse();
    }
}
