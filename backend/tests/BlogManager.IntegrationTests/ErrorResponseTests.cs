using System.Net;
using System.Net.Http.Json;
using System.Text;
using BlogManager.IntegrationTests.Support;

namespace BlogManager.IntegrationTests;

public sealed class ErrorResponseTests(PostgresFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task Validation_failure_returns_field_keyed_problem_details()
    {
        var client = await NewUserAsync();

        var response = await client.PostAsJsonAsync("/api/v1/posts", new { title = "Hi", content = "short", tags = new[] { "ok", "not ok" }, status = "draft" }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await ProblemAsync(response);
        problem.GetProperty("status").GetInt32().ShouldBe(400);
        problem.GetProperty("traceId").GetString().ShouldNotBeNullOrEmpty();
        problem.GetProperty("correlationId").GetString().ShouldNotBeNullOrEmpty();
        var errors = problem.GetProperty("errors");
        errors.GetProperty("title")[0].GetString().ShouldBe("Title must be between 3 and 150 characters.");
        errors.GetProperty("content").GetArrayLength().ShouldBe(1);
        errors.GetProperty("tags").GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task Unknown_enum_values_are_rejected()
    {
        var client = await NewUserAsync();

        var response = await client.PostAsJsonAsync("/api/v1/posts", PostBody(status: "archived"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await ProblemAsync(response)).GetProperty("errors");
        errors.TryGetProperty("status", out _).ShouldBeTrue();
        errors.TryGetProperty("body", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task Malformed_json_is_a_bad_request()
    {
        var client = await NewUserAsync();

        var response = await client.PostAsync("/api/v1/posts", new StringContent("{ not json", Encoding.UTF8, "application/json"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ProblemAsync(response)).GetProperty("errors").TryGetProperty("body", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Invalid_query_parameters_are_rejected()
    {
        var response = await Anonymous().GetAsync("/api/v1/posts?pageSize=500&sort=popular", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await ProblemAsync(response)).GetProperty("errors");
        errors.TryGetProperty("pageSize", out _).ShouldBeTrue();
        errors.TryGetProperty("sort", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Unknown_routes_return_problem_details()
    {
        var response = await Anonymous().GetAsync($"/api/v1/posts/{Guid.NewGuid()}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ProblemAsync(response)).GetProperty("title").GetString().ShouldBe("Not found");
    }

    [Fact]
    public async Task Correlation_id_is_echoed_or_generated()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("X-Correlation-ID", "client-supplied-id-123");

        var echoed = await Anonymous().SendAsync(request, Ct);
        var generated = await Anonymous().GetAsync("/health/live", Ct);

        echoed.Headers.GetValues("X-Correlation-ID").Single().ShouldBe("client-supplied-id-123");
        generated.Headers.GetValues("X-Correlation-ID").Single().Length.ShouldBe(32);
    }
}
