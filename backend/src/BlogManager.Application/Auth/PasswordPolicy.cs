namespace BlogManager.Application.Auth;

public static class PasswordPolicy
{
    public const int MinLength = 12;
    public const int MaxLength = 128;

    public static bool HasLowercase(string password) => password.Any(char.IsLower);

    public static bool HasUppercase(string password) => password.Any(char.IsUpper);

    public static bool HasDigit(string password) => password.Any(char.IsDigit);

    public static bool HasSymbol(string password) =>
        password.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c));
}
