
using System.Data.Common;

using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Portfolio.Infrastructure.Persistence;

namespace Portfolio.IntegrationTests.Infrastructure;

public sealed class PortfolioApiFactory
    : WebApplicationFactory<Program>
{
    private string? _sqliteConnectionString;

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.UseEnvironment("Testing");

        // A unique shared in-memory database per factory.
        var databaseName = $"PortfolioTests_{Guid.NewGuid():N}";

        _sqliteConnectionString =
            $"Data Source={databaseName};Mode=Memory;Cache=Shared";

        var testKey = Convert.ToBase64String(
            Enumerable.Range(1, 64)
                .Select(value => (byte)value)
                .ToArray());

        var testSettings = new Dictionary<string, string?>
	{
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

        builder.ConfigureServices(services =>
        {
            // Remove the original SQL Server configuration.
            var dbContextDescriptor = services.SingleOrDefault(
                descriptor =>
                    descriptor.ServiceType ==
                    typeof(IDbContextOptionsConfiguration<ApplicationDbContext>));

            if (dbContextDescriptor is not null)
            {
                services.Remove(dbContextDescriptor);
            }

            services.RemoveAll<DbConnection>();
            services.RemoveAll<SqliteConnection>();

            // Keep one connection open to preserve the
            // lifetime of the shared in-memory database.
            services.AddSingleton<SqliteConnection>(_ =>
            {
                var connection = new SqliteConnection(
                    _sqliteConnectionString!);

                connection.Open();

                return connection;
            });

            // Each DbContext gets its own SQLite connection.
            services.AddDbContext<ApplicationDbContext>(
                options =>
                {
                    options.UseSqlite(_sqliteConnectionString!);
                });
        });
    }

    public async Task InitializeDatabaseAsync()
    {
        // Initialize and retain the anchor connection.
        _ = Services.GetRequiredService<SqliteConnection>();

        using var scope = Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        await context.Database.EnsureCreatedAsync();
    }
}
