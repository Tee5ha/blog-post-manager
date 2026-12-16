using System.Text.RegularExpressions;

namespace BlogManager.Domain.Users;

public static partial class EmailAddress
{
    public const int MaxLength = 254;
    public const int LocalPartMaxLength = 64;

    public static string Normalize(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    public static bool IsValid(string? email)
    {
        var normalized = Normalize(email);
        if (normalized.Length is 0 or > MaxLength)
        {
            return false;
        }

        var at = normalized.IndexOf('@', StringComparison.Ordinal);
        return at is > 0 and <= LocalPartMaxLength && Pattern().IsMatch(normalized);
    }

    [GeneratedRegex(
        @"^[a-z0-9!#$%&'*+/=?^_`{|}~-]+(\.[a-z0-9!#$%&'*+/=?^_`{|}~-]+)*@([a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,63}$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex Pattern();
}
