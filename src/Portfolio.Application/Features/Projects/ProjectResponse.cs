namespace Portfolio.Application.Features.Projects;

public sealed class ProjectResponse
{
    public Guid Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string? CoverImageUrl { get; init; }

    public string? RepositoryUrl { get; init; }

    public string? DemoUrl { get; init; }

    public bool IsFeatured { get; init; }

    public bool IsPublished { get; init; }

    public int DisplayOrder { get; init; }

    public DateTimeOffset? PublishedAtUtc { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }
}