using System.Net;
using System.Net.Http.Json;
using BlogManager.Application.Auth;
using BlogManager.IntegrationTests.Support;

namespace BlogManager.IntegrationTests;

public sealed class RateLimitTests(PostgresFixture database) : ApiTestBase(database)
{
    protected override int AuthPermitLimit => 3;

    [Fact]
    public async Task Repeated_logins_are_throttled_with_problem_details()
    {
        var client = Anonymous();
        var statuses = new List<HttpStatusCode>();
        HttpResponseMessage? last = null;

        for (var i = 0; i < 4; i++)
        {
            last = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("ghost@example.com", "not-the-password"), Ct);
            statuses.Add(last.StatusCode);
        }

        statuses.ShouldBe([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests]);
        last!.Headers.RetryAfter.ShouldNotBeNull();
        (await ProblemAsync(last)).GetProperty("status").GetInt32().ShouldBe(429);
    }
}
