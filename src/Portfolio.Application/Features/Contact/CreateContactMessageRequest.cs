
namespace Portfolio.Application.Features.Contact;

public sealed record CreateContactMessageRequest(
    string Name,
    string Email,
    string Subject,
    string Message);
