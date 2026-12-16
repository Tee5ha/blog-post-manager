using FluentValidation;

namespace BlogManager.Application.Common;

internal static class ValidatorExtensions
{
    public static IRuleBuilderOptions<T, string?> TrimmedLength<T>(this IRuleBuilder<T, string?> rule, string label, int min, int max) =>
        rule.Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage($"{label} is required.")
            .Must(value => value is null || value.Trim().Length is var length && length >= min && length <= max)
            .WithMessage($"{label} must be between {min} and {max} characters.");
}
