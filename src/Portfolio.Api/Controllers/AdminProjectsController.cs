
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

using Portfolio.Application.Exceptions;
using Portfolio.Application.Features.Projects;
using Microsoft.AspNetCore.Authorization;
using Portfolio.Infrastructure.Identity;

namespace Portfolio.Api.Controllers;

[ApiController]
[Route("api/admin/projects")]
[Authorize(Roles = IdentitySeeder.AdminRole)]
public sealed class AdminProjectsController : ControllerBase
{
    private readonly ProjectService _projectService;

    private readonly IValidator<CreateProjectRequest> _createValidator;

    private readonly IValidator<UpdateProjectRequest> _updateValidator;

    public AdminProjectsController(
        ProjectService projectService,
        IValidator<CreateProjectRequest> createValidator,
        IValidator<UpdateProjectRequest> updateValidator)
    {
        _projectService = projectService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    // GET: api/admin/projects
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var projects = await _projectService.GetAllAsync(
            cancellationToken);

        return Ok(projects);
    }

    // GET: api/admin/projects/{id}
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

    // POST: api/admin/projects
    [HttpPost]
    public async Task<ActionResult<ProjectResponse>> Create(
        CreateProjectRequest request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _createValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(x => x.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(x => x.ErrorMessage).ToArray());

            return ValidationProblem(
                new ValidationProblemDetails(errors));
        }

        var project = await _projectService.CreateAsync(
            request,
            cancellationToken);

        return CreatedAtRoute(
            "GetAdminProjectById",
            new { id = project.Id },
            project);
    }

    // PUT: api/admin/projects/{id}
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProjectResponse>> Update(
        Guid id,
        UpdateProjectRequest request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _updateValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(x => x.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(x => x.ErrorMessage).ToArray());

            return ValidationProblem(
                new ValidationProblemDetails(errors));
        }

        var project = await _projectService.UpdateAsync(
            id,
            request,
            cancellationToken);

        if (project is null)
            return NotFound();

        return Ok(project);
    }

    // DELETE: api/admin/projects/{id}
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

    // POST: api/admin/projects/{id}/publish
    [HttpPost("{id:guid}/publish")]
    public async Task<ActionResult<ProjectResponse>> Publish(
        Guid id,
        CancellationToken cancellationToken)
    {
        var project = await _projectService.PublishAsync(
            id,
            cancellationToken);

        if (project is null)
            return NotFound();

        return Ok(project);
    }
}
