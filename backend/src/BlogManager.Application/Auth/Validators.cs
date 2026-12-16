using BlogManager.Application.Common;
using BlogManager.Domain.Users;
using FluentValidation;

namespace BlogManager.Application.Auth;

public static class PasswordRules
{
    public const int MinLength = 10;
    public const int MaxLength = 128;
}

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Email is required.")
            .MaximumLength(User.EmailMaxLength).WithMessage($"Email must be at most {User.EmailMaxLength} characters.")
            .EmailAddress().WithMessage("Enter a valid email address.");

        RuleFor(x => x.Password).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Password is required.")
            .Length(PasswordRules.MinLength, PasswordRules.MaxLength)
            .WithMessage($"Password must be between {PasswordRules.MinLength} and {PasswordRules.MaxLength} characters.");

        RuleFor(x => x.DisplayName).Cascade(CascadeMode.Stop)
            .TrimmedLength("Display name", User.DisplayNameMinLength, User.DisplayNameMaxLength);
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Email is required.");
        RuleFor(x => x.Password).NotEmpty().WithMessage("Password is required.");
    }
}
