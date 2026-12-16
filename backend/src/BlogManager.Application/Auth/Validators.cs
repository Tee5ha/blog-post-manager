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
            .Must(p => PasswordPolicy.HasSymbol(p!)).WithMessage("Password must include a symbol, such as ! or #.")
            .Must(p => !PasswordPolicy.HasLongRepeat(p!))
            .WithMessage($"Password must not repeat a character more than {PasswordPolicy.MaxRepeatedCharacters} times in a row.")
            .Must(p => !PasswordPolicy.IsCommon(p!)).WithMessage("This password is too easy to guess. Try a phrase only you would know.")
            .Must((request, p) => !PasswordPolicy.ContainsPersonalInfo(p!, request.Email, request.DisplayName))
            .WithMessage("Password must not contain your name or the start of your email address.");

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
