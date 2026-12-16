namespace BlogManager.Domain.Common;

internal static class Guard
{
    public static string Length(string? value, string field, int min, int max)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length < min || trimmed.Length > max)
        {
            throw new DomainException(field, $"{field} must be between {min} and {max} characters.");
        }

        return trimmed;
    }
}
