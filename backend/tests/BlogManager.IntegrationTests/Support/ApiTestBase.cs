using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using BlogManager.Application.Auth;
using BlogManager.Application.Posts;

namespace BlogManager.IntegrationTests.Support;

public abstract class ApiTestBase(PostgresFixture database) : IAsyncLifetime
{
    public const string AdminEmail = "admin@example.com";
    public const string AdminPassword = "Admin#Demo2026";
    public const string WriterEmail = "writer@example.com";
    public const string WriterPassword = "Writer#Demo2026";

    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    protected ApiFactory Factory { get; private set; } = null!;

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    protected virtual int AuthPermitLimit => 1000;

    public ValueTask InitializeAsync()
    {
        Factory = new ApiFactory(database.ConnectionString, AuthPermitLimit);
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    protected HttpClient Anonymous() => Factory.CreateClient();

    protected async Task<HttpClient> SignedInAsync(string email, string password)
    {
        var client = Factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password), Ct);
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json, Ct);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    protected async Task<HttpClient> NewUserAsync()
    {
        var client = Factory.CreateClient();
        var email = $"user-{Guid.NewGuid():N}@example.com";
        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(email, "Long&Unique-2026", "Test User"), Ct);
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json, Ct);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    protected static object PostBody(string? title = null, string status = "published", string[]? tags = null, string? content = null) => new
    {
        title = title ?? $"Integration post {Guid.NewGuid():N}",
        content = content ?? "Integration test content that is long enough to be valid.",
        tags = tags ?? Array.Empty<string>(),
        status,
    };

    protected static async Task<(PostDto Post, string ETag)> CreatePostAsync(HttpClient client, object body)
    {
        var response = await client.PostAsJsonAsync("/api/v1/posts", body, Ct);
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.Created);
        var post = await response.Content.ReadFromJsonAsync<PostDto>(Json, Ct);
        return (post!, response.Headers.ETag!.Tag);
    }

    protected static async Task<JsonElement> ProblemAsync(HttpResponseMessage response)
    {
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        return await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }
}
