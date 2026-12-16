using System.Collections.Frozen;

namespace BlogManager.Application.Auth;

public static class PasswordPolicy
{
    public const int MinLength = 10;
    public const int MaxLength = 128;
    public const int MaxRepeatedCharacters = 3;
    private const int MinPersonalTokenLength = 3;

    private static readonly FrozenSet<string> CommonWords = new[]
    {
        "password", "passw", "pass", "qwerty", "qwertyuiop", "asdfgh", "asdfghjkl", "zxcvbn", "letmein",
        "welcome", "admin", "administrator", "iloveyou", "monkey", "dragon", "football", "baseball",
        "sunshine", "princess", "master", "shadow", "superman", "trustno", "abc", "abcdef", "login",
        "starwars", "whatever", "freedom", "hello", "secret", "changeme", "default", "folio",
    }.ToFrozenSet(StringComparer.Ordinal);

    public static bool HasLowercase(string password) => password.Any(char.IsLower);

    public static bool HasUppercase(string password) => password.Any(char.IsUpper);

    public static bool HasDigit(string password) => password.Any(char.IsDigit);

    public static bool HasSymbol(string password) =>
        password.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c));

    public static bool HasLongRepeat(string password)
    {
        var run = 1;
        for (var i = 1; i < password.Length; i++)
        {
            run = password[i] == password[i - 1] ? run + 1 : 1;
            if (run > MaxRepeatedCharacters)
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsCommon(string password)
    {
        var letters = new string(password.Where(char.IsLetter).ToArray()).ToLowerInvariant();
        return letters.Length == 0 || CommonWords.Contains(letters);
    }

    public static bool ContainsPersonalInfo(string password, string? email, string? displayName)
    {
        var lowered = password.ToLowerInvariant();
        var localPart = (email ?? string.Empty).Trim().Split('@')[0];
        var nameParts = (displayName ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return nameParts.Append(localPart)
            .Select(token => token.ToLowerInvariant())
            .Where(token => token.Length >= MinPersonalTokenLength)
            .Any(token => lowered.Contains(token, StringComparison.Ordinal));
    }
}
