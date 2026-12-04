
namespace Portfolio.Application.Features.Projects;

public sealed class UpdateProjectRequest
{
    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Summary { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? CoverImageUrl { get; set; }

    public string? RepositoryUrl { get; set; }

    public string? DemoUrl { get; set; }

    public bool IsFeatured { get; set; }

    public int DisplayOrder { get; set; }
}
