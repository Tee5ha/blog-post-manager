using System.Net;
using System.Net.Http.Json;
using BlogManager.Application.Auth;
using BlogManager.IntegrationTests.Support;

namespace BlogManager.IntegrationTests;

public sealed class AuthFlowTests(PostgresFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task Register_sets_an_http_only_refresh_cookie_and_returns_a_token()
    {
        var client = Anonymous();
        var email = $"flow-{Guid.NewGuid():N}@example.com";

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(email, "Long&Unique-2026", "Flow User"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var cookie = response.Headers.GetValues("Set-Cookie").Single();
        cookie.ShouldContain("refresh_token=");
        cookie.ShouldContain("httponly", Case.Insensitive);
        cookie.ShouldContain("samesite=strict", Case.Insensitive);
        cookie.ShouldContain("path=/api/v1/auth", Case.Insensitive);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json, Ct);
        auth!.User.Email.ShouldBe(email);
    }

    [Fact]
    public async Task Duplicate_registration_conflicts()
    {
        var response = await Anonymous().PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(WriterEmail, "Long&Unique-2026", "Copycat"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Wrong_password_and_unknown_email_get_the_same_message()
    {
        var wrongPassword = await Anonymous().PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(AdminEmail, "not-the-password"), Ct);
        var unknown = await Anonymous().PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("ghost@example.com", "not-the-password"), Ct);

        wrongPassword.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        unknown.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ProblemAsync(wrongPassword)).GetProperty("detail").GetString()
            .ShouldBe((await ProblemAsync(unknown)).GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Refresh_rotates_and_reuse_kills_the_session()
    {
        var client = Anonymous();
        var email = $"rotate-{Guid.NewGuid():N}@example.com";
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(email, "Long&Unique-2026", "Rotator"), Ct);
        var original = CookieValue(register);

        var refreshed = await RefreshWithAsync(original);
        refreshed.StatusCode.ShouldBe(HttpStatusCode.OK);
        var rotated = CookieValue(refreshed);
        rotated.ShouldNotBe(original);

        (await RefreshWithAsync(original)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await RefreshWithAsync(rotated)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token()
    {
        var client = Anonymous();
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest($"out-{Guid.NewGuid():N}@example.com", "Long&Unique-2026", "Leaver"), Ct);
        var token = CookieValue(register);

        using var logout = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        logout.Headers.Add("Cookie", $"refresh_token={token}");
        (await Factory.CreateClient().SendAsync(logout, Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await RefreshWithAsync(token)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_returns_the_signed_in_user()
    {
        var client = await SignedInAsync(AdminEmail, AdminPassword);

        var me = await client.GetFromJsonAsync<UserDto>("/api/v1/auth/me", Json, Ct);

        me!.Email.ShouldBe(AdminEmail);
        me.Role.ShouldBe(BlogManager.Domain.Users.UserRole.Admin);
    }

    private async Task<HttpResponseMessage> RefreshWithAsync(string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        request.Headers.Add("Cookie", $"refresh_token={token}");
        return await Factory.CreateClient(new() { HandleCookies = false }).SendAsync(request, Ct);
    }

    private static string CookieValue(HttpResponseMessage response) =>
        response.Headers.GetValues("Set-Cookie").Single().Split(';')[0]["refresh_token=".Length..];
}
