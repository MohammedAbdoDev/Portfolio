
namespace Portfolio.Infrastructure.Identity;

public sealed class RefreshToken
{
    private RefreshToken()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    // Identifies a single login session.
    public Guid FamilyId { get; private set; }

    // SHA-256 hash only. Never store the raw refresh token.
    public string TokenHash { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset ExpiresAtUtc { get; private set; }

    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public string? ReplacedByTokenHash { get; private set; }

    // Optimistic concurrency token.
    public long Version { get; private set; }

    public RefreshToken(
        Guid userId,
        Guid familyId,
        string tokenHash,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        FamilyId = familyId;
        TokenHash = tokenHash;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        Version = 0;
    }

    public void Revoke(
        DateTimeOffset revokedAtUtc,
        string? replacedByTokenHash = null)
    {
        if (RevokedAtUtc.HasValue)
            return;

        RevokedAtUtc = revokedAtUtc;
        ReplacedByTokenHash = replacedByTokenHash;

        Version++;
    }

    public bool IsActive(DateTimeOffset now)
    {
        return RevokedAtUtc is null &&
               ExpiresAtUtc > now;
    }
}
