using Microsoft.AspNetCore.Mvc;
using Portfolio.Application.Exceptions;
using Portfolio.Application.Features.Projects;

namespace Portfolio.Api.Controllers;

[ApiController]
[Route("api/admin/projects")]
public sealed class AdminProjectsController : ControllerBase
{
    private readonly ProjectService _projectService;

    public AdminProjectsController(ProjectService projectService)
    {
        _projectService = projectService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var projects = await _projectService.GetAllAsync(
            cancellationToken);

        return Ok(projects);
    }

    [HttpPost]
    public async Task<ActionResult<ProjectResponse>> Create(
        CreateProjectRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var project = await _projectService.CreateAsync(
                request,
                cancellationToken);

            return CreatedAtRoute(
                "GetAdminProjectById",
                new { id = project.Id },
                project);
        }
        catch (ProjectSlugAlreadyExistsException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}", Name = "GetAdminProjectById")]
    public async Task<ActionResult<ProjectResponse>> GetById(
    Guid id,
    CancellationToken cancellationToken)
    {
        var project = await _projectService.GetByIdAsync(
            id,
            cancellationToken);

        if (project is null)
            return NotFound();

        return Ok(project);
    }


    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProjectResponse>> Update(
        Guid id,
        UpdateProjectRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var project = await _projectService.UpdateAsync(
                id,
                request,
                cancellationToken);

            if (project is null)
                return NotFound();

            return Ok(project);
        }
        catch (ProjectSlugAlreadyExistsException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }



    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var deleted = await _projectService.DeleteAsync(
            id,
            cancellationToken);

        if (!deleted)
            return NotFound();

        return NoContent();
    }



    [HttpPost("{id:guid}/publish")]
    public async Task<ActionResult<ProjectResponse>> Publish(
        Guid id,
        CancellationToken cancellationToken)
    {
        var project = await _projectService.PublishAsync(
            id,
            cancellationToken);

        if (project is null)
        {
            return NotFound();
        }

        return Ok(project);
    }
}