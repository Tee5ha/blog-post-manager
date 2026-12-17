using BlogManager.Application.Common;
using BlogManager.Domain.Users;
using FluentValidation;

namespace BlogManager.Application.Auth;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Email is required.")
            .MaximumLength(EmailAddress.MaxLength).WithMessage($"Email must be at most {EmailAddress.MaxLength} characters.")
            .Must(EmailAddress.IsValid).WithMessage("Enter a valid email address, like name@example.com.");

        RuleFor(x => x.Password).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Password is required.")
            .Length(PasswordPolicy.MinLength, PasswordPolicy.MaxLength)
            .WithMessage($"Password must be between {PasswordPolicy.MinLength} and {PasswordPolicy.MaxLength} characters.")
            .Must(p => PasswordPolicy.HasLowercase(p!)).WithMessage("Password must include a lowercase letter.")
            .Must(p => PasswordPolicy.HasUppercase(p!)).WithMessage("Password must include an uppercase letter.")
            .Must(p => PasswordPolicy.HasDigit(p!)).WithMessage("Password must include a number.")
            .Must(p => PasswordPolicy.HasSymbol(p!)).WithMessage("Password must include a symbol, such as ! or #.");

        RuleFor(x => x.DisplayName).Cascade(CascadeMode.Stop)
            .TrimmedLength("Display name", User.DisplayNameMinLength, User.DisplayNameMaxLength);
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Email is required.")
            .Must(EmailAddress.IsValid).WithMessage("Enter a valid email address, like name@example.com.");
        RuleFor(x => x.Password).NotEmpty().WithMessage("Password is required.");
    }
}
