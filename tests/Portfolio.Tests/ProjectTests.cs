
using Portfolio.Domain.Entities;

namespace Portfolio.Tests;

public class ProjectTests
{
    private static Project CreateValidProject()
    {
        return new Project(
            title: "Portfolio Website",
            slug: "portfolio-website",
            summary: "A professional developer portfolio.",
            description: "A portfolio built with ASP.NET Core."
        );
    }

    [Fact]
    public void Constructor_WithValidData_CreatesProject()
    {
        // Arrange
        var project = CreateValidProject();

        // Assert
        Assert.NotEqual(Guid.Empty, project.Id);
        Assert.Equal("Portfolio Website", project.Title);
        Assert.Equal("portfolio-website", project.Slug);
        Assert.False(project.IsPublished);
        Assert.Null(project.PublishedAtUtc);
    }

    [Fact]
    public void Constructor_WithEmptyTitle_ThrowsException()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() =>
            new Project(
                title: "",
                slug: "portfolio",
                summary: "Portfolio summary",
                description: "Portfolio description"
            ));
    }

    [Fact]
    public void Publish_ChangesProjectStatus()
    {
        // Arrange
        var project = CreateValidProject();

        // Act
        project.Publish();

        // Assert
        Assert.True(project.IsPublished);
        Assert.NotNull(project.PublishedAtUtc);
    }

    [Fact]
    public void Unpublish_ChangesProjectStatus()
    {
        // Arrange
        var project = CreateValidProject();
        project.Publish();

        // Act
        project.Unpublish();

        // Assert
        Assert.False(project.IsPublished);
        Assert.Null(project.PublishedAtUtc);
    }

    [Fact]
    public void ChangeDisplayOrder_WithNegativeValue_ThrowsException()
    {
        // Arrange
        var project = CreateValidProject();

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            project.ChangeDisplayOrder(-1));
    }
}
