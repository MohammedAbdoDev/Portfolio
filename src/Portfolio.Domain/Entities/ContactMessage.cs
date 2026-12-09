
namespace Portfolio.Domain.Entities;

public sealed class ContactMessage
{
    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string Subject { get; private set; } = string.Empty;

    public string Message { get; private set; } = string.Empty;

    public DateTime CreatedAtUtc { get; private set; }

    public bool IsRead { get; private set; }

    private ContactMessage()
    {
    }

    public ContactMessage(
        string name,
        string email,
        string subject,
        string message)
    {
        Id = Guid.NewGuid();

        Name = NormalizeRequired(name, nameof(name), 100);
        Email = NormalizeRequired(email, nameof(email), 254);
        Subject = NormalizeRequired(subject, nameof(subject), 150);
        Message = NormalizeRequired(message, nameof(message), 5000);

        CreatedAtUtc = DateTime.UtcNow;
        IsRead = false;
    }

    public void MarkAsRead()
    {
        IsRead = true;
    }

    private static string NormalizeRequired(
        string value,
        string parameterName,
        int maxLength)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            value,
            parameterName);

        var normalizedValue = value.Trim();

        if (normalizedValue.Length > maxLength)
        {
            throw new ArgumentException(
                $"Value cannot exceed {maxLength} characters.",
                parameterName);
        }

        return normalizedValue;
    }
}
