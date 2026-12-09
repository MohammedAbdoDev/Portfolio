
using FluentValidation;

namespace Portfolio.Application.Features.Contact.Validators;

public sealed class GetContactMessagesRequestValidator
    : AbstractValidator<GetContactMessagesRequest>
{
    public GetContactMessagesRequestValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page must be greater than or equal to 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Page size must be between 1 and 100.");

        RuleFor(x => x)
            .Must(request =>
                request.PageSize < 1 ||
                ((long)request.Page - 1) * request.PageSize <= int.MaxValue)
            .WithMessage("Requested page is too large.");
    }
}
