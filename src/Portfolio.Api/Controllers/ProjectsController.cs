using Microsoft.AspNetCore.Mvc;
using Portfolio.Application.Features.Projects;

namespace Portfolio.Api.Controllers;

[ApiController]
[Route("api/projects")]
public sealed class ProjectsController : ControllerBase
{
    private readonly ProjectService _projectService;

    public ProjectsController(ProjectService projectService)
    {
        _projectService = projectService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var projects = await _projectService.GetPublishedAsync(
            cancellationToken);

        return Ok(projects);
    }

    [HttpGet("{slug}", Name = "GetPublishedProjectBySlug")]
    public async Task<ActionResult<ProjectResponse>> GetBySlug(
        string slug,
        CancellationToken cancellationToken)
    {
        var project = await _projectService.GetPublishedBySlugAsync(
            slug,
            cancellationToken);

        if (project is null)
        {
            return NotFound();
        }

        return Ok(project);
    }
}