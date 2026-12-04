
using Microsoft.EntityFrameworkCore;
using Portfolio.Application.Abstractions.Persistence;
using Portfolio.Domain.Entities;
using Portfolio.Infrastructure.Persistence;

namespace Portfolio.Infrastructure.Persistence.Repositories;

public sealed class ProjectRepository : IProjectRepository
{
    private readonly ApplicationDbContext _context;

    public ProjectRepository(ApplicationDbContext context)
    {
        _context = context;
    }


    public async Task<bool> SlugExistsAsync(
        string slug,
        Guid? excludingProjectId,
        CancellationToken cancellationToken)
    {
        var query = _context.Projects
            .Where(p => p.Slug == slug);

        if (excludingProjectId.HasValue)
        {
            query = query.Where(
                p => p.Id != excludingProjectId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }


    public void Remove(Project project)
    {
        _context.Projects.Remove(project);
    }

    public async Task AddAsync(
    Project project,
    CancellationToken cancellationToken)
    {
        await _context.Projects.AddAsync(project, cancellationToken);
    }

    public async Task<Project?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await _context.Projects
            .FirstOrDefaultAsync(
                p => p.Id == id,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Project>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        return await _context.Projects
            .AsNoTracking()
            .OrderBy(p => p.DisplayOrder)
            .ThenByDescending(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Project>> GetPublishedAsync(
        CancellationToken cancellationToken)
    {
        return await _context.Projects
            .AsNoTracking()
            .Where(p => p.IsPublished)
            .OrderBy(p => p.DisplayOrder)
            .ThenByDescending(p => p.PublishedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<Project?> GetPublishedBySlugAsync(
        string slug,
        CancellationToken cancellationToken)
    {
        return await _context.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.Slug == slug && p.IsPublished,
                cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
