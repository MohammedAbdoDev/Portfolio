
using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

using Portfolio.Infrastructure.Identity;
using Portfolio.IntegrationTests.Infrastructure;

namespace Portfolio.IntegrationTests;

public sealed class SqlServerRefreshConcurrencyTests
{
    private const string TestEmail =
        "sqlserver-concurrency@example.com";

    private const string TestPassword =
        "IntegrationAdmin123!";

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task ConcurrentRefresh_WithSameToken_RevokesOnlyItsFamily()
    {
        // Arrange
        await using var factory =
            new SqlServerPortfolioApiFactory();

        await factory.InitializeDatabaseAsync();

        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var user = new ApplicationUser
            {
                UserName = TestEmail,
                Email = TestEmail,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(
                user,
                TestPassword);

            Assert.True(
                result.Succeeded,
                string.Join(
                    "; ",
                    result.Errors.Select(x => x.Description)));
        }

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                HandleCookies = false
            });

        client.DefaultRequestHeaders.Add(
            "Origin",
            "http://localhost:5173");

        // Login
        using var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                Email = TestEmail,
                Password = TestPassword
            });

        Assert.Equal(
            HttpStatusCode.OK,
            loginResponse.StatusCode);

        var initialCookie = ExtractCookie(loginResponse);

        // Act: two concurrent refresh requests.
        var task1 = SendRefreshAsync(client, initialCookie);
        var task2 = SendRefreshAsync(client, initialCookie);

        var responses = await Task.WhenAll(task1, task2);

        try
        {
            var successful = responses
                .Where(x => x.StatusCode == HttpStatusCode.OK)
                .ToArray();

            var rejected = responses
                .Where(x => x.StatusCode == HttpStatusCode.Unauthorized)
                .ToArray();

            // Only one request may win.
            Assert.Single(successful);
            Assert.Single(rejected);

            // The losing request detects reuse.
            // The replacement token must now be revoked.
            var replacementCookie = ExtractCookie(successful[0]);

            using var followUpResponse = await SendRefreshAsync(
                client,
                replacementCookie);

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                followUpResponse.StatusCode);
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
    }

    private static string ExtractCookie(
        HttpResponseMessage response)
    {
        Assert.True(
            response.Headers.TryGetValues(
                "Set-Cookie",
                out var values));

        var value = values!.First();

        var separator = value.IndexOf(';');

        return separator >= 0
            ? value[..separator]
            : value;
    }

    private static async Task<HttpResponseMessage> SendRefreshAsync(
        HttpClient client,
        string cookie)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/refresh");

        request.Headers.TryAddWithoutValidation(
            "Cookie",
            cookie);

        return await client.SendAsync(request);
    }
}
