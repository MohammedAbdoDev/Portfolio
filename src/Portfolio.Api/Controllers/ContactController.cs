
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Portfolio.Application.Features.Contact;

namespace Portfolio.Api.Controllers;

[ApiController]
[Route("api/contact")]
[EnableRateLimiting("contact-submit")]
public sealed class ContactController(
    ContactMessageService contactMessageService,
    IValidator<CreateContactMessageRequest> validator)
    : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateContactMessageRequest request,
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

            var problemDetails = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred."
            };

            return BadRequest(problemDetails);
        }

        await contactMessageService.CreateAsync(
            request,
            cancellationToken);

        return Ok(new
        {
            message = "Your message has been sent successfully."
        });
    }
}
