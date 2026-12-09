
namespace Portfolio.Application.Features.Contact.DTOs;

public sealed record ContactMessageListItemResponse(
    Guid Id,
    string Name,
    string Email,
    string Subject,
    DateTime CreatedAtUtc,
    bool IsRead);
