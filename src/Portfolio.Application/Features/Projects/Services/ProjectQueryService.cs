
using Portfolio.Application.Abstractions.Persistence;
using Portfolio.Application.Features.Projects.DTOs;

namespace Portfolio.Application.Features.Projects.Services;

public sealed class ProjectQueryService : IProjectQueryService
{
    private readonly IProjectRepository _projectRepository;

    public ProjectQueryService(IProjectRepository projectRepository)
    {
        _projectRepository = projectRepository;
    }

    public async Task<IReadOnlyList<ProjectResponse>> GetPublishedAsync(
        CancellationToken cancellationToken)
    {
        var projects = await _projectRepository.GetPublishedAsync(
            cancellationToken);

        return projects.Select(MapToResponse).ToList();
    }

    public async Task<ProjectResponse?> GetPublishedBySlugAsync(
        string slug,
        CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetPublishedBySlugAsync(
            slug,
            cancellationToken);

        return project is null ? null : MapToResponse(project);
    }

    private static ProjectResponse MapToResponse(
        Portfolio.Domain.Entities.Project project)
    {
        return new ProjectResponse
        {
            Id = project.Id,
            Title = project.Title,
            Slug = project.Slug,
            Summary = project.Summary,
            Description = project.Description,
            CoverImageUrl = project.CoverImageUrl,
            RepositoryUrl = project.RepositoryUrl,
            DemoUrl = project.DemoUrl,
            IsFeatured = project.IsFeatured,
            IsPublished = project.IsPublished,
            DisplayOrder = project.DisplayOrder,
            PublishedAtUtc = project.PublishedAtUtc,
            CreatedAtUtc = project.CreatedAtUtc
        };
    }
}
