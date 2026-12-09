
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Application.Features.Contact;
using Portfolio.Application.Features.Contact.DTOs;
using Portfolio.Infrastructure.Identity;

namespace Portfolio.Api.Controllers;

[ApiController]
[Route("api/admin/contact-messages")]
[Authorize(Roles = IdentitySeeder.AdminRole)]
public sealed class AdminContactMessagesController(
    ContactMessageService contactMessageService,
    IValidator<GetContactMessagesRequest> validator)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedContactMessagesResponse>> GetAll(
        [FromQuery] GetContactMessagesRequest request,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group
                        .Select(error => error.ErrorMessage)
                        .ToArray());

            return ValidationProblem(
                new ValidationProblemDetails(errors));
        }

        var result = await contactMessageService.GetPagedAsync(
            request,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ContactMessageDetailsResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await contactMessageService.GetByIdAsync(
            id,
            cancellationToken);

        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await contactMessageService.MarkAsReadAsync(
            id,
            cancellationToken);

        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await contactMessageService.DeleteAsync(
            id,
            cancellationToken);

        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }
}
