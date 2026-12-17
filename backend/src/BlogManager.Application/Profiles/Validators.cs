using BlogManager.Application.Common;
using BlogManager.Domain.Users;
using FluentValidation;

namespace BlogManager.Application.Profiles;

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.DisplayName).Cascade(CascadeMode.Stop)
            .TrimmedLength("Display name", User.DisplayNameMinLength, User.DisplayNameMaxLength);

        RuleFor(x => x.Bio)
            .Must(bio => bio is null || bio.Trim().Length <= User.BioMaxLength)
            .WithMessage($"Bio must be at most {User.BioMaxLength} characters.");
    }
}
