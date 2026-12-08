
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Portfolio.Infrastructure.Persistence;

namespace Portfolio.IntegrationTests.Infrastructure;

public sealed class SqlServerPortfolioApiFactory
    : WebApplicationFactory<Program>
{
    private readonly string _databaseName =
        $"PortfolioConcurrency_{Guid.NewGuid():N}";

    private readonly string _connectionString;
    private readonly string _masterConnectionString;

    public SqlServerPortfolioApiFactory()
    {
        var connectionBuilder = new SqlConnectionStringBuilder
        {
            DataSource = @"(localdb)\MSSQLLocalDB",
            InitialCatalog = _databaseName,
            IntegratedSecurity = true,
            TrustServerCertificate = true
        };

        _connectionString = connectionBuilder.ConnectionString;

        connectionBuilder.InitialCatalog = "master";

        _masterConnectionString =
            connectionBuilder.ConnectionString;
    }

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.UseEnvironment("Testing");

        var testKey = Convert.ToBase64String(
            Enumerable.Range(1, 64)
                .Select(value => (byte)value)
                .ToArray());

        var testSettings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = _connectionString,

            ["Jwt:Issuer"] = "Portfolio.IntegrationTests",
            ["Jwt:Audience"] = "Portfolio.IntegrationTests",
            ["Jwt:SigningKey"] = testKey,
            ["Jwt:AccessTokenMinutes"] = "10",
            ["Jwt:RefreshTokenDays"] = "7",

            ["Cors:AllowedOrigins:0"] = "http://localhost:5173"
        };

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(testSettings);
        });
    }

    public async Task InitializeDatabaseAsync()
    {
        using var scope = Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        // Apply the actual EF Core migrations to SQL Server.
        await context.Database.MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        await using var connection =
            new SqlConnection(_masterConnectionString);

        await connection.OpenAsync();

        await using var command = connection.CreateCommand();

        command.CommandText =
            """
            DECLARE @quotedName nvarchar(258) =
                QUOTENAME(@databaseName);

            IF DB_ID(@databaseName) IS NOT NULL
            BEGIN
                EXEC(
                    N'ALTER DATABASE ' + @quotedName +
                    N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; ' +
                    N'DROP DATABASE ' + @quotedName + N';'
                );
            END;
            """;

        command.Parameters.AddWithValue(
            "@databaseName",
            _databaseName);

        await command.ExecuteNonQueryAsync();
    }
}
