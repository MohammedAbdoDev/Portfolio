
using System.Text.RegularExpressions;
using FluentValidation;

using Portfolio.Application.Features.Projects;

namespace Portfolio.Application.Features.Projects.Validators;

public sealed class CreateProjectRequestValidator
    : AbstractValidator<CreateProjectRequest>
{
    public CreateProjectRequestValidator()
    {
        RuleFor(x => x.Title)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Project title is required.")
            .MaximumLength(120)
            .WithMessage("Title cannot exceed 120 characters.");

        RuleFor(x => x.Slug)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Project slug is required.")
            .MaximumLength(160)
            .WithMessage("Slug cannot exceed 160 characters.")
            .Must(BeValidSlug)
            .WithMessage(
                "Slug must contain only letters, numbers and single hyphens.");

        RuleFor(x => x.Summary)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Project summary is required.")
            .MaximumLength(300)
            .WithMessage("Summary cannot exceed 300 characters.");

        RuleFor(x => x.Description)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Project description is required.")
            .MaximumLength(20000)
            .WithMessage("Description cannot exceed 20000 characters.");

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
