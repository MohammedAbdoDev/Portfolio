
using System.ComponentModel.DataAnnotations;
using FluentValidation;

namespace Portfolio.Application.Features.Contact.Validators;

public sealed class CreateContactMessageRequestValidator
    : AbstractValidator<CreateContactMessageRequest>
{
    public CreateContactMessageRequestValidator()
    {
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("Name is required.")
            .MaximumLength(100);

        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("Email is required.")
            .Must(value => value.Trim().Length <= 254)
            .WithMessage("Email must not exceed 254 characters.")
            .Must(value => new EmailAddressAttribute()
                .IsValid(value.Trim()))
            .WithMessage("Email must be a valid email address.");

        RuleFor(x => x.Subject)
            .Cascade(CascadeMode.Stop)
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("Subject is required.")
            .MaximumLength(150);

        RuleFor(x => x.Message)
            .Cascade(CascadeMode.Stop)
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("Message is required.")
            .MaximumLength(5000);
    }
}
