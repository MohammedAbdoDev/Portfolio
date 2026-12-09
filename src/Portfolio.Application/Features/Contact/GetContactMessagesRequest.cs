
namespace Portfolio.Application.Features.Contact;

public sealed record GetContactMessagesRequest(
    int Page = 1,
    int PageSize = 10,
    bool? IsRead = null);
