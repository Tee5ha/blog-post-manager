namespace BlogManager.Api.Auth;

public sealed class RefreshTokenCookieOptions
{
    public const string SectionName = "Auth";

    public bool RefreshCookieSecure { get; set; } = true;
}

internal static class RefreshTokenCookie
{
    public const string Name = "refresh_token";
    public const string Path = "/api/v1/auth";

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Write(HttpResponse response, string token, DateTimeOffset expiresAt, bool secure) =>
        response.Cookies.Append(Name, token, Build(secure, expiresAt));

    public static void Clear(HttpResponse response, bool secure) =>
        response.Cookies.Delete(Name, Build(secure, expires: null));

    private static CookieOptions Build(bool secure, DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = secure,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        Expires = expires,
        IsEssential = true,
    };
}
