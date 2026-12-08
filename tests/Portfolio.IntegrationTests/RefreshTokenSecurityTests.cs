
using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

using Portfolio.Infrastructure.Identity;
using Portfolio.IntegrationTests.Infrastructure;

namespace Portfolio.IntegrationTests;

public sealed class RefreshTokenSecurityTests
{
    private const string TestPassword = "IntegrationAdmin123!";

    private const string TestEmail =
        "refresh-security@example.com";

    // =====================================================
    // Factory
    // =====================================================

    private static async Task<PortfolioApiFactory>
        CreateFactoryAsync()
    {
        var factory = new PortfolioApiFactory();

        await factory.InitializeDatabaseAsync();

        return factory;
    }

    // =====================================================
    // Create Test User
    // =====================================================

    private static async Task CreateUserAsync(
        PortfolioApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();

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

    // =====================================================
    // Create Independent Device Client
    // =====================================================

    private static HttpClient CreateDeviceClient(
    PortfolioApiFactory factory)
    {
        var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                HandleCookies = false
            });

        client.DefaultRequestHeaders.Add(
            "Origin",
            "http://localhost:5173");

        return client;
    }

    // =====================================================
    // Login And Extract Refresh Cookie
    // =====================================================

    private static async Task<string>
        LoginAndGetRefreshCookieAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                Email = TestEmail,
                Password = TestPassword
            });

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        return ExtractCookiePair(response);
    }

    // =====================================================
    // Extract Cookie
    // =====================================================

    private static string ExtractCookiePair(
        HttpResponseMessage response)
    {
        Assert.True(
            response.Headers.TryGetValues(
                "Set-Cookie",
                out var cookieHeaders),
            "The response did not contain a Set-Cookie header.");

        var setCookie = cookieHeaders!.FirstOrDefault();

        Assert.False(
            string.IsNullOrWhiteSpace(setCookie));

        // Keep only the cookie name and value.
        var separator = setCookie!.IndexOf(';');

        return separator >= 0
            ? setCookie[..separator]
            : setCookie;
    }

    // =====================================================
    // Send Refresh Request
    // =====================================================

    private static async Task<HttpResponseMessage>
        SendRefreshAsync(
            HttpClient client,
            string refreshCookie)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/refresh");

        request.Headers.TryAddWithoutValidation(
            "Cookie",
            refreshCookie);

        return await client.SendAsync(request);
    }

    // =====================================================
    // Send Logout Request
    // =====================================================

    private static async Task<HttpResponseMessage>
        SendLogoutAsync(
            HttpClient client,
            string refreshCookie)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/logout");

        request.Headers.TryAddWithoutValidation(
            "Cookie",
            refreshCookie);

        return await client.SendAsync(request);
    }

    // =====================================================
    // Test 1:
    // Reusing a rotated token revokes only its family.
    // =====================================================

    [Fact]
    public async Task
        ReusingRotatedToken_RevokesOnlyItsSessionFamily()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();

        await CreateUserAsync(factory);

        using var deviceA = CreateDeviceClient(factory);
        using var deviceB = CreateDeviceClient(factory);

        var deviceAInitialCookie =
            await LoginAndGetRefreshCookieAsync(deviceA);

        var deviceBInitialCookie =
            await LoginAndGetRefreshCookieAsync(deviceB);

        // Act 1: Device A rotates its token.
        using var firstRefreshResponse =
            await SendRefreshAsync(
                deviceA,
                deviceAInitialCookie);

        Assert.Equal(
            HttpStatusCode.OK,
            firstRefreshResponse.StatusCode);

        var deviceARotatedCookie =
            ExtractCookiePair(firstRefreshResponse);

        // Act 2: Replay the old token from Device A.
        using var replayResponse =
            await SendRefreshAsync(
                deviceA,
                deviceAInitialCookie);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            replayResponse.StatusCode);

        // Act 3: Try the replacement token from Device A.
        using var deviceAAfterReplay =
            await SendRefreshAsync(
                deviceA,
                deviceARotatedCookie);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            deviceAAfterReplay.StatusCode);

        // Act 4: Device B must remain unaffected.
        using var deviceBRefreshResponse =
            await SendRefreshAsync(
                deviceB,
                deviceBInitialCookie);

        Assert.Equal(
            HttpStatusCode.OK,
            deviceBRefreshResponse.StatusCode);
    }

    // =====================================================
    // Test 2:
    // Logout revokes only the current session family.
    // =====================================================

    [Fact]
    public async Task
        Logout_RevokesOnlyCurrentSessionFamily()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();

        await CreateUserAsync(factory);

        using var deviceA = CreateDeviceClient(factory);
        using var deviceB = CreateDeviceClient(factory);

        var deviceACookie =
            await LoginAndGetRefreshCookieAsync(deviceA);

        var deviceBCookie =
            await LoginAndGetRefreshCookieAsync(deviceB);

        // Act 1: Logout from Device A.
        using var logoutResponse =
            await SendLogoutAsync(
                deviceA,
                deviceACookie);

        Assert.Equal(
            HttpStatusCode.NoContent,
            logoutResponse.StatusCode);

        // Act 2: Device A attempts to refresh.
        using var deviceARefreshResponse =
            await SendRefreshAsync(
                deviceA,
                deviceACookie);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            deviceARefreshResponse.StatusCode);

        // Act 3: Device B attempts to refresh.
        using var deviceBRefreshResponse =
            await SendRefreshAsync(
                deviceB,
                deviceBCookie);

        Assert.Equal(
            HttpStatusCode.OK,
            deviceBRefreshResponse.StatusCode);
    }


    [Fact]
    public async Task
        Login_WhenRateLimitExceeded_ReturnsTooManyRequests()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();

        using var client = CreateDeviceClient(factory);

        // Act: Five requests are permitted.
        for (var i = 0; i < 5; i++)
        {
            using var response = await client.PostAsJsonAsync(
                "/api/auth/login",
                new
                {
                    Email = "unknown@example.com",
                    Password = "WrongPassword123!"
                });

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        // Sixth request must be rejected by the rate limiter.
        using var limitedResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                Email = "unknown@example.com",
                Password = "WrongPassword123!"
            });

        // Assert
        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            limitedResponse.StatusCode);

        Assert.Equal(
            "application/problem+json",
            limitedResponse.Content.Headers.ContentType?.MediaType);

        Assert.True(
            limitedResponse.Headers.Contains("Retry-After"));
    }


    // =====================================================
    // Test 3:
    // Two concurrent refresh requests using the same token.
    // =====================================================

    [Fact]
    public async Task
        ConcurrentRefresh_WithSameToken_DoesNotIssueTwoValidSessions()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();

        await CreateUserAsync(factory);

        using var client = CreateDeviceClient(factory);

        var initialCookie =
            await LoginAndGetRefreshCookieAsync(client);

        // Act: Send two requests concurrently.
        var request1 = SendRefreshAsync(
            client,
            initialCookie);

        var request2 = SendRefreshAsync(
            client,
            initialCookie);

        var responses = await Task.WhenAll(
            request1,
            request2);

        try
        {
            // Count successful and rejected requests.
            var successfulResponses = responses
                .Where(x =>
                    x.StatusCode == HttpStatusCode.OK)
                .ToArray();

            var rejectedResponses = responses
                .Where(x =>
                    x.StatusCode == HttpStatusCode.Unauthorized)
                .ToArray();

            // Exactly one request should win.
            Assert.Single(successfulResponses);
            Assert.Single(rejectedResponses);

            // Extract the token issued by the winning request.
            var replacementCookie = ExtractCookiePair(
                successfulResponses[0]);

            // The losing request detects replay and revokes
            // the session family according to our policy.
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


    [Fact]
    public async Task
        Login_WithUntrustedOrigin_ReturnsForbidden()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();

        using var client = CreateDeviceClient(factory);

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/login");

        request.Headers.TryAddWithoutValidation(
            "Origin",
            "https://attacker.example");

        request.Headers.TryAddWithoutValidation(
            "Sec-Fetch-Site",
            "cross-site");

        request.Content = JsonContent.Create(new
        {
            Email = "unknown@example.com",
            Password = "WrongPassword123!"
        });

        // Act
        using var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);

        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
    }


    [Fact]
    public async Task Login_WithTrustedOrigin_IsNotRejectedByCsrf()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/login");

        request.Headers.TryAddWithoutValidation(
            "Origin",
            "http://localhost:5173");

        request.Content = JsonContent.Create(new
        {
            Email = "unknown@example.com",
            Password = "WrongPassword123!"
        });

        using var response = await client.SendAsync(request);

        // 401 means the request passed CSRF validation
        // and reached the login endpoint.
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithTrustedRefererAndNoOrigin_IsNotRejectedByCsrf()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/login");

        request.Headers.Referrer =
            new Uri("http://localhost:5173/login");

        request.Content = JsonContent.Create(new
        {
            Email = "unknown@example.com",
            Password = "WrongPassword123!"
        });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithoutOriginAndReferer_ReturnsForbidden()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/login");

        request.Content = JsonContent.Create(new
        {
            Email = "unknown@example.com",
            Password = "WrongPassword123!"
        });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithUntrustedOriginAndTrustedReferer_ReturnsForbidden()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/login");

        request.Headers.TryAddWithoutValidation(
            "Origin",
            "https://attacker.example");

        request.Headers.Referrer =
            new Uri("http://localhost:5173/login");

        request.Content = JsonContent.Create(new
        {
            Email = "unknown@example.com",
            Password = "WrongPassword123!"
        });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }


    [Fact]
    public async Task Refresh_WithoutOriginAndReferer_ReturnsForbidden()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();

        await CreateUserAsync(factory);

        using var trustedClient = CreateDeviceClient(factory);

        using var untrustedClient = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                HandleCookies = false
            });

        var refreshCookie =
            await LoginAndGetRefreshCookieAsync(trustedClient);

        // Act: Send refresh without Origin or Referer.
        using var rejectedResponse = await SendRefreshAsync(
            untrustedClient,
            refreshCookie);

        // Assert: CSRF middleware must reject the request.
        Assert.Equal(
            HttpStatusCode.Forbidden,
            rejectedResponse.StatusCode);

        // The token must remain valid because the request
        // was rejected before reaching the refresh endpoint.
        using var validRefreshResponse = await SendRefreshAsync(
            trustedClient,
            refreshCookie);

        Assert.Equal(
            HttpStatusCode.OK,
            validRefreshResponse.StatusCode);
    }

    [Fact]
    public async Task Logout_WithoutOriginAndReferer_ReturnsForbidden()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();

        await CreateUserAsync(factory);

        using var trustedClient = CreateDeviceClient(factory);

        using var untrustedClient = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                HandleCookies = false
            });

        var refreshCookie =
            await LoginAndGetRefreshCookieAsync(trustedClient);

        // Act: Send logout without Origin or Referer.
        using var rejectedResponse = await SendLogoutAsync(
            untrustedClient,
            refreshCookie);

        // Assert: CSRF middleware must reject the request.
        Assert.Equal(
            HttpStatusCode.Forbidden,
            rejectedResponse.StatusCode);

        // The session must remain valid because logout
        // was rejected before reaching the logout endpoint.
        using var validRefreshResponse = await SendRefreshAsync(
            trustedClient,
            refreshCookie);

        Assert.Equal(
            HttpStatusCode.OK,
            validRefreshResponse.StatusCode);
    }


}
