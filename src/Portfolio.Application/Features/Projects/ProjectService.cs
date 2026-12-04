using Portfolio.Application.Abstractions.Persistence;
using Portfolio.Application.Exceptions;
using Portfolio.Domain.Entities;


namespace Portfolio.Application.Features.Projects;

public sealed class ProjectService
{
    private readonly IProjectRepository _repository;

    public ProjectService(IProjectRepository repository)
    {
        _repository = repository;
    }

    public async Task<ProjectResponse> CreateAsync(
        CreateProjectRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Slug))
        {
            throw new ArgumentException("Slug is required.");
        }

        var normalizedSlug = request.Slug.Trim().ToLowerInvariant();

        var slugExists = await _repository.SlugExistsAsync(
            normalizedSlug,
            null,
            cancellationToken);

        if (slugExists)
        {
            throw new ProjectSlugAlreadyExistsException(normalizedSlug);
        }

        var project = new Project(
            request.Title,
            normalizedSlug,
            request.Summary,
            request.Description,
            request.CoverImageUrl,
            request.RepositoryUrl,
            request.DemoUrl);

        await _repository.AddAsync(project, cancellationToken);

        await _repository.SaveChangesAsync(cancellationToken);

        return MapToResponse(project);
    }


    public async Task<ProjectResponse?> UpdateAsync(
        Guid id,
        UpdateProjectRequest request,
        CancellationToken cancellationToken)
    {
        // 1. Find existing project
        var project = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (project is null)
            return null;

        // 2. Validate Slug
        if (string.IsNullOrWhiteSpace(request.Slug))
        {
            throw new ArgumentException("Slug is required.");
        }

        var normalizedSlug = request.Slug
            .Trim()
            .ToLowerInvariant();

        // 3. Check duplicate Slug excluding current project
        var slugExists = await _repository.SlugExistsAsync(
            normalizedSlug,
            id,
            cancellationToken);

        if (slugExists)
        {
            throw new ProjectSlugAlreadyExistsException(
                normalizedSlug);
        }

        // 4. Update project details
        project.UpdateDetails(
            request.Title,
            normalizedSlug,
            request.Summary,
            request.Description,
            request.CoverImageUrl,
            request.RepositoryUrl,
            request.DemoUrl);

        // 5. Update additional properties
        project.SetFeatured(request.IsFeatured);

        project.ChangeDisplayOrder(request.DisplayOrder);

        // 6. Save changes
        await _repository.SaveChangesAsync(cancellationToken);

        return MapToResponse(project);
    }



    public async Task<bool> DeleteAsync(
    Guid id,
    CancellationToken cancellationToken)
    {
        var project = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (project is null)
            return false;

        _repository.Remove(project);

        await _repository.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<IReadOnlyList<ProjectResponse>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        var projects = await _repository.GetAllAsync(cancellationToken);

        return projects.Select(MapToResponse).ToList();
    }

    public async Task<IReadOnlyList<ProjectResponse>> GetPublishedAsync(
        CancellationToken cancellationToken)
    {
        var projects = await _repository.GetPublishedAsync(
            cancellationToken);

        return projects.Select(MapToResponse).ToList();
    }

    public async Task<ProjectResponse?> GetPublishedBySlugAsync(
        string slug,
        CancellationToken cancellationToken)
    {
        var project = await _repository.GetPublishedBySlugAsync(
            slug,
            cancellationToken);

        return project is null ? null : MapToResponse(project);
    }

    public async Task<ProjectResponse?> PublishAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var project = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (project is null)
        {
            return null;
        }

        project.Publish();

        await _repository.SaveChangesAsync(cancellationToken);

        return MapToResponse(project);
    }

    public async Task<ProjectResponse?> GetByIdAsync(
    Guid id,
    CancellationToken cancellationToken)
    {
        var project = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        return project is null
            ? null
            : MapToResponse(project);
    }

    private static ProjectResponse MapToResponse(Project project)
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
