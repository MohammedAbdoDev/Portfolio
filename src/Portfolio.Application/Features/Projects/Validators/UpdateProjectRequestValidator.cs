
using System.Text.RegularExpressions;
using FluentValidation;

using Portfolio.Application.Features.Projects;

namespace Portfolio.Application.Features.Projects.Validators;

public sealed class UpdateProjectRequestValidator
    : AbstractValidator<UpdateProjectRequest>
{
    public UpdateProjectRequestValidator()
    {
        RuleFor(x => x.Title)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(120);

        RuleFor(x => x.Slug)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(160)
            .Must(BeValidSlug)
            .WithMessage("Invalid project slug format.");

        RuleFor(x => x.Summary)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(300);

        RuleFor(x => x.Description)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(20000);

        RuleFor(x => x.CoverImageUrl)
            .MaximumLength(2048)
            .Must(BeValidOptionalHttpUrl)
            .WithMessage("Cover image URL must be a valid HTTP or HTTPS URL.");

        RuleFor(x => x.RepositoryUrl)
            .MaximumLength(2048)
            .Must(BeValidOptionalHttpUrl)
            .WithMessage("Repository URL must be a valid HTTP or HTTPS URL.");

        RuleFor(x => x.DemoUrl)
            .MaximumLength(2048)
            .Must(BeValidOptionalHttpUrl)
            .WithMessage("Demo URL must be a valid HTTP or HTTPS URL.");

        RuleFor(x => x.DisplayOrder)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Display order cannot be negative.");
    }

    private static bool BeValidSlug(string? slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return false;

        return Regex.IsMatch(
            slug.Trim(),
            @"^[a-zA-Z0-9]+(?:-[a-zA-Z0-9]+)*$");
    }

    private static bool BeValidOptionalHttpUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return true;

        return Uri.TryCreate(
                   value.Trim(),
                   UriKind.Absolute,
                   out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp
                   || uri.Scheme == Uri.UriSchemeHttps);
    }
}
