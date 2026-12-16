using Testcontainers.PostgreSql;

namespace BlogManager.IntegrationTests.Support;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        await using var initializer = new ApiFactory(ConnectionString, initializeDatabase: true);
        initializer.CreateClient().Dispose();
    }

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
