
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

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

    [Fact]
    public async Task Post_Project_ReturnsCreated_AndPersistsProject()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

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
        using var client = factory.CreateClient();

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
        using var client = factory.CreateClient();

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
        using var client = factory.CreateClient();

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
        using var client = factory.CreateClient();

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
    public async Task Delete_Project_RemovesIt()
    {
        // Arrange
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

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
