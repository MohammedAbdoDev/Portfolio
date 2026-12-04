
namespace Portfolio.Application.Features.Projects.DTOs;

public sealed record ProjectResponse(
    Guid Id,
    string Title,
    string Slug,
    string Summary,
    string Description,
    string? CoverImageUrl,
    string? RepositoryUrl,
    string? DemoUrl,
    bool IsFeatured,
    DateTimeOffset? PublishedAtUtc
);
