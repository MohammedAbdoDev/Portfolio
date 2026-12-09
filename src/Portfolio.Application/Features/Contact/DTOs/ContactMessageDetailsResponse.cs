
namespace Portfolio.Application.Features.Contact.DTOs;

public sealed record ContactMessageDetailsResponse(
    Guid Id,
    string Name,
    string Email,
    string Subject,
    string Message,
    DateTime CreatedAtUtc,
    bool IsRead);
