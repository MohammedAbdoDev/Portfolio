
namespace Portfolio.Infrastructure.Identity;

public sealed class RefreshTokenCleanupOptions
{
    public const string SectionName =
        "Security:RefreshTokenCleanup";

    public int IntervalHours { get; set; } = 24;

    public int RetentionDays { get; set; } = 30;

    public int BatchSize { get; set; } = 500;
}
