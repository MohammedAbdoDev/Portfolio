
using Portfolio.Application.Features.Projects.DTOs;

namespace Portfolio.Application.Features.Projects.Services;

public interface IProjectQueryService
{
    Task<IReadOnlyList<ProjectResponse>> GetPublishedAsync(
        CancellationToken cancellationToken);

    Task<ProjectResponse?> GetPublishedBySlugAsync(
        string slug,
        CancellationToken cancellationToken);
}
