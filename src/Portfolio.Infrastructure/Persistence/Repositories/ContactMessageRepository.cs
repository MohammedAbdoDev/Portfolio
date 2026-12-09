
using Microsoft.EntityFrameworkCore;
using Portfolio.Application.Abstractions.Persistence;
using Portfolio.Application.Features.Contact;
using Portfolio.Application.Features.Contact.DTOs;
using Portfolio.Domain.Entities;

namespace Portfolio.Infrastructure.Persistence.Repositories;

public sealed class ContactMessageRepository(
    ApplicationDbContext dbContext)
    : IContactMessageRepository
{
    public async Task AddAsync(
        ContactMessage contactMessage,
        CancellationToken cancellationToken = default)
    {
        await dbContext.ContactMessages.AddAsync(
            contactMessage,
            cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedContactMessagesResponse> GetPagedAsync(
        GetContactMessagesRequest request,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ContactMessage> query = dbContext.ContactMessages
            .AsNoTracking();

        if (request.IsRead.HasValue)
        {
            query = query.Where(
                message => message.IsRead == request.IsRead.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var offset = (int)(
            ((long)request.Page - 1) * request.PageSize);

        var items = await query
            .OrderByDescending(message => message.CreatedAtUtc)
            .ThenByDescending(message => message.Id)
            .Skip(offset)
            .Take(request.PageSize)
            .Select(message => new ContactMessageListItemResponse(
                message.Id,
                message.Name,
                message.Email,
                message.Subject,
                message.CreatedAtUtc,
                message.IsRead))
            .ToListAsync(cancellationToken);

        var totalPages = totalCount == 0
            ? 0
            : ((totalCount - 1) / request.PageSize) + 1;

        return new PagedContactMessagesResponse(
            items,
            request.Page,
            request.PageSize,
            totalCount,
            totalPages);
    }

    public async Task<ContactMessageDetailsResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ContactMessages
            .AsNoTracking()
            .Where(message => message.Id == id)
            .Select(message => new ContactMessageDetailsResponse(
                message.Id,
                message.Name,
                message.Email,
                message.Subject,
                message.Message,
                message.CreatedAtUtc,
                message.IsRead))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> MarkAsReadAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var message = await dbContext.ContactMessages
            .FirstOrDefaultAsync(
                message => message.Id == id,
                cancellationToken);

        if (message is null)
        {
            return false;
        }

        if (!message.IsRead)
        {
            message.MarkAsRead();

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    public async Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var message = await dbContext.ContactMessages
            .FirstOrDefaultAsync(
                message => message.Id == id,
                cancellationToken);

        if (message is null)
        {
            return false;
        }

        dbContext.ContactMessages.Remove(message);

        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }
}
