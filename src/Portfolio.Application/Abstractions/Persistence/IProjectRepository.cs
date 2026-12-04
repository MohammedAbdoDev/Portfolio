
using Portfolio.Domain.Entities;

namespace Portfolio.Application.Abstractions.Persistence;

public interface IProjectRepository
{
    // Create
    Task AddAsync(
        Project project,
        CancellationToken cancellationToken);

    // Read
    Task<Project?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Project>> GetAllAsync(
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Project>> GetPublishedAsync(
        CancellationToken cancellationToken);

    Task<Project?> GetPublishedBySlugAsync(
        string slug,
        CancellationToken cancellationToken);

    // Validation
    Task<bool> SlugExistsAsync(
        string slug,
        Guid? excludingProjectId,
        CancellationToken cancellationToken);

    // Delete
    void Remove(Project project);

    // Persistence
    Task SaveChangesAsync(
        CancellationToken cancellationToken);
}
