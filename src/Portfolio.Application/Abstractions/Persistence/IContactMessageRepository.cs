
using Portfolio.Application.Features.Contact;
using Portfolio.Application.Features.Contact.DTOs;
using Portfolio.Domain.Entities;

namespace Portfolio.Application.Abstractions.Persistence;

public interface IContactMessageRepository
{
    Task AddAsync(
        ContactMessage contactMessage,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task<PagedContactMessagesResponse> GetPagedAsync(
        GetContactMessagesRequest request,
        CancellationToken cancellationToken = default);

    Task<ContactMessageDetailsResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> MarkAsReadAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
