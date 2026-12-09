
using Portfolio.Application.Abstractions.Persistence;
using Portfolio.Application.Features.Contact.DTOs;
using Portfolio.Domain.Entities;

namespace Portfolio.Application.Features.Contact;

public sealed class ContactMessageService(
    IContactMessageRepository contactMessageRepository)
{
    public async Task CreateAsync(
        CreateContactMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var contactMessage = new ContactMessage(
            request.Name,
            request.Email,
            request.Subject,
            request.Message);

        await contactMessageRepository.AddAsync(
            contactMessage,
            cancellationToken);

        await contactMessageRepository.SaveChangesAsync(
            cancellationToken);
    }

    public async Task<PagedContactMessagesResponse> GetPagedAsync(
        GetContactMessagesRequest request,
        CancellationToken cancellationToken = default)
    {
        return await contactMessageRepository.GetPagedAsync(
            request,
            cancellationToken);
    }

    public async Task<ContactMessageDetailsResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await contactMessageRepository.GetByIdAsync(
            id,
            cancellationToken);
    }

    public async Task<bool> MarkAsReadAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await contactMessageRepository.MarkAsReadAsync(
            id,
            cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await contactMessageRepository.DeleteAsync(
            id,
            cancellationToken);
    }
}
