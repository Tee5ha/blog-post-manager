using BlogManager.Application.Common;
using BlogManager.Domain.Reading;
using FluentValidation;

namespace BlogManager.Application.Reading;

public sealed class SaveNoteRequestValidator : AbstractValidator<SaveNoteRequest>
{
    public SaveNoteRequestValidator()
    {
        RuleFor(x => x.Body).Cascade(CascadeMode.Stop)
            .TrimmedLength("Note", 1, PostNote.BodyMaxLength);
    }
}

public sealed class LibraryQueryValidator : AbstractValidator<LibraryQuery>
{
    public LibraryQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Page must be 1 or more.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, LibraryQuery.MaxPageSize)
            .WithMessage($"Page size must be between 1 and {LibraryQuery.MaxPageSize}.");
    }
}
