
using Portfolio.Application.Exceptions;
using Portfolio.Application.Features.Projects;
using Portfolio.Domain.Entities;
using Portfolio.Tests.Fakes;

namespace Portfolio.Tests;

public class ProjectServiceTests
{
    private static CreateProjectRequest CreateRequest()
    {
        return new CreateProjectRequest
        {
            Title = "Portfolio Website",
            Slug = "portfolio-website",
            Summary = "Professional portfolio website.",
            Description = "Built with ASP.NET Core.",
            RepositoryUrl = "https://github.com/example/portfolio"
        };
    }

    private static Project CreateExistingProject(
        string title = "Existing Project",
        string slug = "existing-project")
    {
        return new Project(
            title,
            slug,
            "Project summary",
            "Project description");
    }

    [Fact]
    public async Task CreateAsync_WithValidData_CreatesProject()
    {
        // Arrange
        var repository = new FakeProjectRepository();
        var service = new ProjectService(repository);

        var request = CreateRequest();

        // Act
        var result = await service.CreateAsync(
            request,
            CancellationToken.None);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(request.Title, result.Title);
        Assert.Equal(request.Slug, result.Slug);

        Assert.Single(repository.Projects);
        Assert.Equal(1, repository.SaveChangesCount);
    }

    [Fact]
    public async Task CreateAsync_WithDuplicateSlug_ThrowsException()
    {
        // Arrange
        var repository = new FakeProjectRepository();
        repository.Seed(CreateExistingProject(
            slug: "portfolio-website"));

        var service = new ProjectService(repository);

        // Act & Assert
        await Assert.ThrowsAsync<ProjectSlugAlreadyExistsException>(
            () => service.CreateAsync(
                CreateRequest(),
                CancellationToken.None));

        Assert.Single(repository.Projects);
    }

    [Fact]
    public async Task UpdateAsync_WithSameSlug_UpdatesProject()
    {
        // Arrange
        var repository = new FakeProjectRepository();

        var existingProject = CreateExistingProject(
            slug: "existing-project");

        repository.Seed(existingProject);

        var service = new ProjectService(repository);

        var request = new UpdateProjectRequest
        {
            Title = "Updated Project",
            Slug = "existing-project",
            Summary = "Updated summary",
            Description = "Updated description",
            IsFeatured = true,
            DisplayOrder = 2
        };

        // Act
        var result = await service.UpdateAsync(
            existingProject.Id,
            request,
            CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Updated Project", result.Title);
        Assert.True(result.IsFeatured);
        Assert.Equal(2, result.DisplayOrder);

        Assert.Equal(1, repository.SaveChangesCount);
    }

    [Fact]
    public async Task PublishAsync_WithExistingProject_PublishesProject()
    {
        // Arrange
        var repository = new FakeProjectRepository();

        var project = CreateExistingProject();
        repository.Seed(project);

        var service = new ProjectService(repository);

        // Act
        var result = await service.PublishAsync(
            project.Id,
            CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsPublished);
        Assert.NotNull(result.PublishedAtUtc);

        Assert.Equal(1, repository.SaveChangesCount);
    }

    [Fact]
    public async Task DeleteAsync_WithExistingProject_RemovesProject()
    {
        // Arrange
        var repository = new FakeProjectRepository();

        var project = CreateExistingProject();
        repository.Seed(project);

        var service = new ProjectService(repository);

        // Act
        var result = await service.DeleteAsync(
            project.Id,
            CancellationToken.None);

        // Assert
        Assert.True(result);
        Assert.Empty(repository.Projects);

        Assert.Equal(1, repository.SaveChangesCount);
    }

    [Fact]
    public async Task GetByIdAsync_WithUnknownId_ReturnsNull()
    {
        // Arrange
        var repository = new FakeProjectRepository();
        var service = new ProjectService(repository);

        // Act
        var result = await service.GetByIdAsync(
            Guid.NewGuid(),
            CancellationToken.None);

        // Assert
        Assert.Null(result);
    }


    [Fact]
    public async Task UpdateAsync_WithDuplicateSlug_ThrowsException()
    {
        // Arrange
        var repository = new FakeProjectRepository();

        var firstProject = CreateExistingProject(
            title: "First Project",
            slug: "first-project");

        var secondProject = CreateExistingProject(
            title: "Second Project",
            slug: "second-project");

        repository.Seed(firstProject);
        repository.Seed(secondProject);

        var service = new ProjectService(repository);

        var request = new UpdateProjectRequest
        {
            Title = "Updated First Project",
            Slug = "second-project",
            Summary = "Updated summary",
            Description = "Updated description",
            IsFeatured = true,
            DisplayOrder = 1
        };

        // Act & Assert
        await Assert.ThrowsAsync<ProjectSlugAlreadyExistsException>(
            () => service.UpdateAsync(
                firstProject.Id,
                request,
                CancellationToken.None));

        // Verify that the original project was not modified
        Assert.Equal("First Project", firstProject.Title);
        Assert.Equal("first-project", firstProject.Slug);

        // No changes should have been saved
        Assert.Equal(0, repository.SaveChangesCount);
    }


    [Fact]
    public async Task DeleteAsync_WithUnknownId_ReturnsFalse()
    {
        // Arrange
        var repository = new FakeProjectRepository();

        var service = new ProjectService(repository);

        var unknownProjectId = Guid.NewGuid();

        // Act
        var result = await service.DeleteAsync(
            unknownProjectId,
            CancellationToken.None);

        // Assert
        Assert.False(result);

        Assert.Empty(repository.Projects);

        // No database save should be requested
        Assert.Equal(0, repository.SaveChangesCount);
    }

}
