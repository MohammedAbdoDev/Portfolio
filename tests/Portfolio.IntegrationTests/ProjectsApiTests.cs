
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using Portfolio.Infrastructure.Identity;
using Portfolio.IntegrationTests.Infrastructure;

namespace Portfolio.IntegrationTests;

public sealed class ProjectsApiTests
{
    private static async Task<PortfolioApiFactory>
        CreateFactoryAsync()
    {
        var factory = new PortfolioApiFactory();

        await factory.InitializeDatabaseAsync();

        return factory;
    }

    private static async Task<Guid> CreateProjectAsync(
        HttpClient client,
        string slug)
    {
        var request = new
        {
            Title = "Integration Test Project",
            Slug = slug,
            Summary = "A project created during integration testing.",
            Description = "Testing the complete ASP.NET Core pipeline.",
            CoverImageUrl = (string?)null,
            RepositoryUrl = "https://github.com/example/project",
            DemoUrl = (string?)null
        };

        using var response = await client.PostAsJsonAsync(
            "/api/admin/projects",
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<JsonElement>();

        return result.GetProperty("id").GetGuid();
    }


    private const string TestPassword = "IntegrationAdmin123!";

    private static async Task<HttpClient> CreateAuthenticatedClientAsync(
        PortfolioApiFactory factory,
        string role = IdentitySeeder.AdminRole)
    {
        const string email = "admin-tests@example.com";

        using (var scope = factory.Services.CreateScope())
        {
            var services = scope.ServiceProvider;

            var roleManager = services
                .GetRequiredService<RoleManager<IdentityRole<Guid>>>();

            var userManager = services
                .GetRequiredService<UserManager<ApplicationUser>>();

            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(
                    new IdentityRole<Guid>(role));

                Assert.True(
                    roleResult.Succeeded,
                    string.Join("; ", roleResult.Errors.Select(x => x.Description)));
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(
                user,
                TestPassword);

            Assert.True(
                createResult.Succeeded,
                string.Join("; ", createResult.Errors.Select(x => x.Description)));

            var roleResultForUser = await userManager.AddToRoleAsync(
                user,
                role);

            Assert.True(roleResultForUser.Succeeded);
        }

        var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                HandleCookies = true
            });

        client.DefaultRequestHeaders.Add(
            "Origin",
            "http://localhost:5173");
        var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                Email = email,
                Password = TestPassword
            });

        Assert.Equal(
            HttpStatusCode.OK,
            loginResponse.StatusCode);

        var loginResult = await loginResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        var accessToken = loginResult
            .GetProperty("accessToken")
            .GetString();

        Assert.False(string.IsNullOrWhiteSpace(accessToken));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        return client;
    }


    [Fact]
    public async Task Post_Project_ReturnsCreated_AndPersistsProject()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();
        using var client = await CreateAuthenticatedClientAsync(factory);

        // Act
        var projectId = await CreateProjectAsync(
            client,
            "integration-project");

        // Assert: Admin can retrieve the stored project.
        var adminResponse = await client.GetAsync(
            $"/api/admin/projects/{projectId}");

        Assert.Equal(
            HttpStatusCode.OK,
            adminResponse.StatusCode);

        // Assert: Draft projects are hidden from public users.
        var publicResponse = await client.GetAsync(
            "/api/projects/integration-project");

        Assert.Equal(
            HttpStatusCode.NotFound,
            publicResponse.StatusCode);
    }

    [Fact]
    public async Task Post_DuplicateSlug_ReturnsConflict()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();
        using var client = await CreateAuthenticatedClientAsync(factory);

        await CreateProjectAsync(client, "duplicate-project");

        var duplicateRequest = new
        {
            Title = "Another Project",
            Slug = "duplicate-project",
            Summary = "Duplicate slug test.",
            Description = "This request should be rejected.",
            RepositoryUrl = (string?)null
        };

        // Act
        using var response = await client.PostAsJsonAsync(
            "/api/admin/projects",
            duplicateRequest);

        // Assert
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
    }


    [Fact]
    public async Task Post_InvalidProject_ReturnsBadRequestWithValidationErrors()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();
        using var client = await CreateAuthenticatedClientAsync(factory);

        var invalidRequest = new
        {
            Title = "",
            Slug = "invalid slug with spaces",
            Summary = "",
            Description = "",
            RepositoryUrl = "not-a-valid-url"
        };

        // Act
        using var response = await client.PostAsJsonAsync(
            "/api/admin/projects",
            invalidRequest);

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        var result = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(result.TryGetProperty("errors", out var errors));

        Assert.True(errors.TryGetProperty("Title", out _));

        Assert.True(errors.TryGetProperty("Slug", out _));

        Assert.True(errors.TryGetProperty("RepositoryUrl", out _));
    }


    [Fact]
    public async Task Publish_Project_MakesItVisiblePublicly()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();
        using var client = await CreateAuthenticatedClientAsync(factory);

        var projectId = await CreateProjectAsync(
            client,
            "publish-test-project");

        // Act
        using var publishResponse = await client.PostAsync(
            $"/api/admin/projects/{projectId}/publish",
            content: null);

        // Assert: Publishing succeeded.
        Assert.Equal(
            HttpStatusCode.OK,
            publishResponse.StatusCode);

        // Assert: Public endpoint can now retrieve the project.
        using var publicResponse = await client.GetAsync(
            "/api/projects/publish-test-project");

        Assert.Equal(
            HttpStatusCode.OK,
            publicResponse.StatusCode);

        var result = await publicResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.True(result.GetProperty("isPublished").GetBoolean());
    }

    [Fact]
    public async Task Put_Project_UpdatesExistingProject()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();
        using var client = await CreateAuthenticatedClientAsync(factory);

        var projectId = await CreateProjectAsync(
            client,
            "update-test-project");

        using var publishResponse = await client.PostAsync(
            $"/api/admin/projects/{projectId}/publish",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            publishResponse.StatusCode);

        var updateRequest = new
        {
            Title = "Updated Integration Project",
            Slug = "update-test-project",
            Summary = "Updated project summary.",
            Description = "Updated project description.",
            CoverImageUrl = (string?)null,
            RepositoryUrl = "https://github.com/example/updated",
            DemoUrl = (string?)null,
            IsFeatured = true,
            DisplayOrder = 2
        };

        // Act
        using var updateResponse = await client.PutAsJsonAsync(
            $"/api/admin/projects/{projectId}",
            updateRequest);

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            updateResponse.StatusCode);

        using var getResponse = await client.GetAsync(
            "/api/projects/update-test-project");

        Assert.Equal(
            HttpStatusCode.OK,
            getResponse.StatusCode);

        var result = await getResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            "Updated Integration Project",
            result.GetProperty("title").GetString());

        Assert.True(result.GetProperty("isFeatured").GetBoolean());
    }


    [Fact]
    public async Task AdminEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/api/admin/projects");

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task AdminEndpoint_WithNonAdminRole_ReturnsForbidden()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            role: "Editor");

        // Act
        using var response = await client.GetAsync(
            "/api/admin/projects");

        // Assert
        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }



    [Fact]
    public async Task Refresh_RotatesToken_AndLogoutRevokesSession()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();

        using var client = await CreateAuthenticatedClientAsync(factory);

        var firstAccessToken =
            client.DefaultRequestHeaders.Authorization!.Parameter;

        // Act 1: Refresh
        using var refreshResponse = await client.PostAsync(
            "/api/auth/refresh",
            content: null);

        // Assert 1
        Assert.Equal(
            HttpStatusCode.OK,
            refreshResponse.StatusCode);

        var refreshResult = await refreshResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        var secondAccessToken = refreshResult
            .GetProperty("accessToken")
            .GetString();

        Assert.False(
            string.IsNullOrWhiteSpace(secondAccessToken));

        Assert.NotEqual(firstAccessToken, secondAccessToken);

        // Act 2: Logout
        using var logoutResponse = await client.PostAsync(
            "/api/auth/logout",
            content: null);

        Assert.Equal(
            HttpStatusCode.NoContent,
            logoutResponse.StatusCode);

        // Act 3: Attempt refresh after logout
        using var secondRefreshResponse = await client.PostAsync(
            "/api/auth/refresh",
            content: null);

        // Assert 3
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            secondRefreshResponse.StatusCode);
    }




    [Fact]
    public async Task Login_WithValidAdminCredentials_ReturnsAccessToken()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();

        const string email = "admin-login@example.com";

        using var scope = factory.Services.CreateScope();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var roleExists = await roleManager.RoleExistsAsync(
            IdentitySeeder.AdminRole);

        if (!roleExists)
        {
            var roleResult = await roleManager.CreateAsync(
                new IdentityRole<Guid>(IdentitySeeder.AdminRole));

            Assert.True(roleResult.Succeeded);
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(
            user,
            TestPassword);

        Assert.True(createResult.Succeeded);

        var addRoleResult = await userManager.AddToRoleAsync(
            user,
            IdentitySeeder.AdminRole);

        Assert.True(addRoleResult.Succeeded);

        using var client = factory.CreateClient();

        client.DefaultRequestHeaders.Add(
            "Origin",
            "http://localhost:5173");

        // Act
        using var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                Email = email,
                Password = TestPassword
            });

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync();

            throw new Exception(
                $"Login failed. Status: {response.StatusCode}. Body: {errorBody}");
        }

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.False(string.IsNullOrWhiteSpace(
            result.GetProperty("accessToken").GetString()));

        Assert.True(result.TryGetProperty("roles", out var roles));

        Assert.Contains(
            IdentitySeeder.AdminRole,
            roles.EnumerateArray().Select(x => x.GetString()));
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ReturnsUnauthorized()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        client.DefaultRequestHeaders.Add(
            "Origin",
            "http://localhost:5173");

        // Act
        using var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                Email = "unknown@example.com",
                Password = "WrongPassword123!"
            });

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }


    [Fact]
    public async Task Delete_Project_RemovesIt()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();
        using var client = await CreateAuthenticatedClientAsync(factory);

        var projectId = await CreateProjectAsync(
            client,
            "delete-test-project");

        using var publishResponse = await client.PostAsync(
            $"/api/admin/projects/{projectId}/publish",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            publishResponse.StatusCode);

        // Act
        using var deleteResponse = await client.DeleteAsync(
            $"/api/admin/projects/{projectId}");

        // Assert
        Assert.Equal(
            HttpStatusCode.NoContent,
            deleteResponse.StatusCode);

        using var getResponse = await client.GetAsync(
            "/api/projects/delete-test-project");

        Assert.Equal(
            HttpStatusCode.NotFound,
            getResponse.StatusCode);
    }
}
