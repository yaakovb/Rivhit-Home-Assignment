using Testcontainers.MsSql;

[assembly: AssemblyFixture(typeof(TimeClock.IntegrationTests.Infrastructure.SqlServerFixture))]

namespace TimeClock.IntegrationTests.Infrastructure;

/// <summary>
/// One real SQL Server container for the whole test run (D-032). Each test class
/// creates its own database on it, so tests don't share state.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    // The same pinned cumulative update as docker-compose.yml; change both together.
    public const string Image = "mcr.microsoft.com/mssql/server:2022-CU27-GDR2-ubuntu-22.04";

    private readonly MsSqlContainer _container = new MsSqlBuilder(Image).Build();

    /// <summary>A connection string to <paramref name="database"/> on the container.</summary>
    public string ConnectionStringFor(string database) =>
        new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = database,
        }.ConnectionString;

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
