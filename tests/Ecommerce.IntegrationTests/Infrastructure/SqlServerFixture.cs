using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;
using Xunit;

namespace Ecommerce.IntegrationTests.Infrastructure;

public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-CU13-ubuntu-22.04")
        .WithPassword("Ecommerce_Test_Only!2026Strong")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        Console.WriteLine("Starting the SQL Server Testcontainer.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        await _container.StartAsync(timeout.Token);
        Console.WriteLine("SQL Server Testcontainer is ready.");
    }

    public async Task DisposeAsync()
    {
        Console.WriteLine("Stopping the SQL Server Testcontainer.");
        await _container.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(60));
    }

    public async Task<SqlServerTestDatabase> CreateDatabaseAsync()
    {
        var name = "EcommerceTests_" + Guid.NewGuid().ToString("N");
        var masterBuilder = new SqlConnectionStringBuilder(ConnectionString)
        {
            InitialCatalog = "master",
            ConnectTimeout = 30
        };

        await using var connection = new SqlConnection(masterBuilder.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandTimeout = 30;
        command.CommandText = $"CREATE DATABASE [{name}]";
        await command.ExecuteNonQueryAsync();

        var databaseBuilder = new SqlConnectionStringBuilder(ConnectionString)
        {
            InitialCatalog = name,
            ConnectTimeout = 30
        };

        return new SqlServerTestDatabase(this, name, databaseBuilder.ConnectionString);
    }

    internal async Task DropDatabaseAsync(string name)
    {
        var masterBuilder = new SqlConnectionStringBuilder(ConnectionString)
        {
            InitialCatalog = "master",
            ConnectTimeout = 30
        };

        await using var connection = new SqlConnection(masterBuilder.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandTimeout = 30;
        command.CommandText = $"IF DB_ID(N'{name}') IS NOT NULL BEGIN ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]; END";
        await command.ExecuteNonQueryAsync();
    }
}

public sealed class SqlServerTestDatabase : IAsyncDisposable
{
    private readonly SqlServerFixture _fixture;

    internal SqlServerTestDatabase(SqlServerFixture fixture, string name, string connectionString)
    {
        _fixture = fixture;
        Name = name;
        ConnectionString = connectionString;
    }

    public string Name { get; }
    public string ConnectionString { get; }

    public ValueTask DisposeAsync() => new(_fixture.DropDatabaseAsync(Name));
}
