using System.Net;
using System.Net.Http.Json;
using BlogManager.Application.Assist;
using BlogManager.IntegrationTests.Support;

namespace BlogManager.IntegrationTests;

public sealed class AssistTests(PostgresFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task Signed_in_users_get_heuristic_suggestions_without_an_api_key()
    {
        var client = await NewUserAsync();

        var response = await client.PostAsJsonAsync(
            "/api/v1/assist/suggestions",
            new SuggestionRequest("Budgeting", "Budgeting for irregular income means planning around your leanest month of income."),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var suggestions = await response.Content.ReadFromJsonAsync<ContentSuggestions>(Json, Ct);
        suggestions!.Source.ShouldBe("heuristic");
        suggestions.Tags.ShouldContain("income");
    }

    [Fact]
    public async Task Anonymous_users_cannot_use_the_assistant()
    {
        var response = await Anonymous().PostAsJsonAsync("/api/v1/assist/suggestions", new SuggestionRequest(null, "Some content that is long enough."), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
