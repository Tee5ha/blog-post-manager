using System.Net;
using BlogManager.IntegrationTests.Support;

namespace BlogManager.IntegrationTests;

public sealed class OperationsTests(PostgresFixture database) : ApiTestBase(database)
{
    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/scalar/")]
    public async Task Operational_endpoints_respond(string path)
    {
        (await Anonymous().GetAsync(path, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
