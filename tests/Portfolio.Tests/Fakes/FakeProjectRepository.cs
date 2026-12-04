
using Portfolio.Application.Abstractions.Persistence;
using Portfolio.Domain.Entities;

namespace Portfolio.Tests.Fakes;

public sealed class FakeProjectRepository : IProjectRepository
{
    private readonly List<Project> _projects = [];

    public IReadOnlyList<Project> Projects => _projects;

    public int SaveChangesCount { get; private set; }

    public void Seed(Project project)
    {
        _projects.Add(project);
    }

    public Task<bool> SlugExistsAsync(
        string slug,
        Guid? excludingProjectId,
        CancellationToken cancellationToken)
    {
        var exists = _projects.Any(p =>
            p.Slug == slug &&
            (!excludingProjectId.HasValue ||
             p.Id != excludingProjectId.Value));

        return Task.FromResult(exists);
    }

    public Task AddAsync(
        Project project,
        CancellationToken cancellationToken)
    {
        _projects.Add(project);

        return Task.CompletedTask;
    }

    public Task<Project?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var project = _projects.FirstOrDefault(p => p.Id == id);

        return Task.FromResult(project);
    }

    public Task<IReadOnlyList<Project>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<Project>>(
            _projects.ToList());
    }

    public Task<IReadOnlyList<Project>> GetPublishedAsync(
        CancellationToken cancellationToken)
    {
        var projects = _projects
            .Where(p => p.IsPublished)
            .OrderBy(p => p.DisplayOrder)
            .ToList();

        return Task.FromResult<IReadOnlyList<Project>>(projects);
    }

    public Task<Project?> GetPublishedBySlugAsync(
        string slug,
        CancellationToken cancellationToken)
    {
        var project = _projects.FirstOrDefault(
            p => p.Slug == slug && p.IsPublished);

        return Task.FromResult(project);
    }

    public void Remove(Project project)
    {
        _projects.Remove(project);
    }

    public Task SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        SaveChangesCount++;

        return Task.CompletedTask;
    }
}
