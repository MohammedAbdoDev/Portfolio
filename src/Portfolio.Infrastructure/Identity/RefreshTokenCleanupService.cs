
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Portfolio.Infrastructure.Persistence;

namespace Portfolio.Infrastructure.Identity;

public sealed class RefreshTokenCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RefreshTokenCleanupOptions _options;
    private readonly ILogger<RefreshTokenCleanupService> _logger;

    public RefreshTokenCleanupService(
        IServiceScopeFactory scopeFactory,
        IOptions<RefreshTokenCleanupOptions> options,
        ILogger<RefreshTokenCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Refresh Token cleanup service started.");

        using var timer = new PeriodicTimer(
            TimeSpan.FromHours(_options.IntervalHours));

        try
        {
            // Run cleanup once when the service starts.
            await ExecuteCleanupSafelyAsync(stoppingToken);

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await ExecuteCleanupSafelyAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Expected during application shutdown.
        }

        _logger.LogInformation(
            "Refresh Token cleanup service stopped.");
    }

    private async Task ExecuteCleanupSafelyAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            var deletedCount =
                await CleanupExpiredTokensAsync(cancellationToken);

            _logger.LogInformation(
                "Refresh Token cleanup completed. " +
                "DeletedTokenCount: {DeletedTokenCount}",
                deletedCount);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Refresh Token cleanup failed.");
        }
    }


    public async Task<int> CleanupExpiredTokensAsync(
        CancellationToken cancellationToken)
    {
        var totalDeleted = 0;

        var retentionCutoff = DateTimeOffset.UtcNow.AddDays(
            -_options.RetentionDays);

        while (!cancellationToken.IsCancellationRequested)
        {
            using var scope = _scopeFactory.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // Delete a token only when its entire session family
            // has exceeded the retention period.
            var candidates = context.RefreshTokens
                .Where(token =>
                    !context.RefreshTokens.Any(familyToken =>
                        familyToken.UserId == token.UserId &&
                        familyToken.FamilyId == token.FamilyId &&
                        (
                            familyToken.RevokedAtUtc
                            ?? familyToken.ExpiresAtUtc
                        ) > retentionCutoff))
                .OrderBy(token => token.ExpiresAtUtc)
                .Take(_options.BatchSize);

            var deleted = await candidates.ExecuteDeleteAsync(
                cancellationToken);

            totalDeleted += deleted;

            if (deleted < _options.BatchSize)
                break;
        }

        return totalDeleted;
    }

}
