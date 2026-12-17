using BlogManager.Application.Common;
using BlogManager.Domain.Posts;
using FluentValidation;

namespace BlogManager.Application.Posts;

public sealed class SavePostRequestValidator : AbstractValidator<SavePostRequest>
{
    public SavePostRequestValidator()
    {
        RuleFor(x => x.Title).Cascade(CascadeMode.Stop)
            .TrimmedLength("Title", Post.TitleMinLength, Post.TitleMaxLength);

        RuleFor(x => x.Content).Cascade(CascadeMode.Stop)
            .TrimmedLength("Content", Post.ContentMinLength, Post.ContentMaxLength);

        RuleFor(x => x.Excerpt)
            .Must(excerpt => excerpt is null || excerpt.Trim().Length <= Post.ExcerptMaxLength)
            .WithMessage($"Excerpt must be at most {Post.ExcerptMaxLength} characters.");

        RuleFor(x => x.Status).Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Status is required.")
            .IsInEnum().WithMessage("Status must be draft or published.");

        RuleFor(x => x.Tags)
            .Must(tags => tags is null || tags.Select(Tag.Normalize).Distinct(StringComparer.Ordinal).Count() <= Post.MaxTags)
            .WithMessage($"A post can have at most {Post.MaxTags} tags.");

        RuleForEach(x => x.Tags)
            .Must(tag => Tag.IsValid(Tag.Normalize(tag)))
            .WithMessage($"Tags must be {Tag.MinLength}-{Tag.MaxLength} characters of letters, digits or hyphens.");
    }
}

public sealed class PostListQueryValidator : AbstractValidator<PostListQuery>
{
    public const int SearchMaxLength = 100;

    public PostListQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Page must be 1 or more.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, PostListQuery.MaxPageSize)
            .WithMessage($"Page size must be between 1 and {PostListQuery.MaxPageSize}.");

        RuleFor(x => x.Search)
            .MaximumLength(SearchMaxLength)
            .WithMessage($"Search must be at most {SearchMaxLength} characters.");

        RuleFor(x => x.Tag)
            .Must(tag => tag is null || Tag.IsValid(Tag.Normalize(tag)))
            .WithMessage("Tag is not valid.");

        RuleFor(x => x.Sort)
            .Must(sort => PostSortNames.All.Contains(sort))
            .WithMessage($"Sort must be one of: {string.Join(", ", PostSortNames.All)}.");

        RuleFor(x => x.Author)
            .Must(author => author is null || author == "me")
            .WithMessage("Author filter only supports 'me'.");

        RuleFor(x => x.AuthorId)
            .Null().When(x => x.Author is not null)
            .WithMessage("Use either author=me or authorId, not both.");
    }
}
