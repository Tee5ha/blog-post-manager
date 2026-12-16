using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BlogManager.IntegrationTests.Support;

public sealed class ApiFactory(string connectionString, int authPermitLimit = 1000, bool initializeDatabase = false) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Blog", connectionString);
        builder.UseSetting("Database:MigrateOnStartup", initializeDatabase.ToString());
        builder.UseSetting("Database:Seed", initializeDatabase.ToString());
        builder.UseSetting("Jwt:SigningKey", "integration-tests-signing-key-that-is-long-enough");
        builder.UseSetting("Auth:RefreshCookieSecure", "false");
        builder.UseSetting("Http:UseHttpsRedirection", "false");
        builder.UseSetting("OpenApi:Enabled", "true");
        builder.UseSetting("Logging:Json", "false");
        builder.UseSetting("RateLimiting:AuthPermitLimit", authPermitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture));
        builder.UseSetting("RateLimiting:WritePermitLimit", "1000");
    }
}
