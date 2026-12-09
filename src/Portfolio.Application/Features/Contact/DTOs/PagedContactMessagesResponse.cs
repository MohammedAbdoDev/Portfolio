
namespace Portfolio.Application.Features.Contact.DTOs;

public sealed record PagedContactMessagesResponse(
    IReadOnlyList<ContactMessageListItemResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);
