
using System.Security.Cryptography;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Portfolio.Infrastructure.Identity;
using Portfolio.Infrastructure.Persistence;
using Portfolio.IntegrationTests.Infrastructure;

using Xunit;

namespace Portfolio.IntegrationTests;

public sealed class SqlServerRefreshTokenCleanupTests
{
    private const string TestEmail = "cleanup-test@example.com";

    private const string TestPassword = "IntegrationCleanup123!";

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task Cleanup_DeletesOnlyFamiliesPastRetentionWindow()
    {
        // Arrange
        await using var factory =
            new SqlServerPortfolioApiFactory();

        await factory.InitializeDatabaseAsync();

        Guid userId;

        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var user = new ApplicationUser
            {
                UserName = TestEmail,
                Email = TestEmail,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(
                user,
                TestPassword);

            Assert.True(
                result.Succeeded,
                string.Join(
                    "; ",
                    result.Errors.Select(x => x.Description)));

            userId = user.Id;
        }

        var now = DateTimeOffset.UtcNow;

        // Family 1:
        // Contains an old token and a recently revoked token.
        // The entire family must be retained.

        var recentFamilyId = Guid.NewGuid();

        var oldTokenInRecentFamily = CreateRevokedToken(
            userId,
            recentFamilyId,
            now.AddDays(-100),
            now.AddDays(-80),
            now.AddDays(-45));

        var recentTokenInSameFamily = CreateRevokedToken(
            userId,
            recentFamilyId,
            now.AddDays(-20),
            now.AddDays(10),
            now.AddDays(-5));

        // Family 2:
        // Every token has exceeded the retention period.
        // The entire family should be deleted.

        var oldFamilyId = Guid.NewGuid();

        var oldFamilyToken1 = CreateRevokedToken(
            userId,
            oldFamilyId,
            now.AddDays(-100),
            now.AddDays(-90),
            now.AddDays(-85));

        var oldFamilyToken2 = CreateRevokedToken(
            userId,
            oldFamilyId,
            now.AddDays(-85),
            now.AddDays(-70),
            now.AddDays(-65));

        // Family 3:
        // Contains an active token and must be retained.

        var activeFamilyId = Guid.NewGuid();

        var activeToken = new RefreshToken(
            userId,
            activeFamilyId,
            GenerateTokenHash(),
            now,
            now.AddDays(30));

        // Save test tokens.
        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            context.RefreshTokens.AddRange(
                oldTokenInRecentFamily,
                recentTokenInSameFamily,
                oldFamilyToken1,
                oldFamilyToken2,
                activeToken);

            await context.SaveChangesAsync();
        }

        // Create cleanup service without starting its background loop.
        var cleanupService = new RefreshTokenCleanupService(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new RefreshTokenCleanupOptions
            {
                IntervalHours = 24,
                RetentionDays = 30,
                BatchSize = 1
            }),
            NullLogger<RefreshTokenCleanupService>.Instance);

        // Act
        var deletedCount =
            await cleanupService.CleanupExpiredTokensAsync(
                CancellationToken.None);

        // Assert
        Assert.Equal(2, deletedCount);

        using var verificationScope =
            factory.Services.CreateScope();

        var verificationContext = verificationScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var remainingTokens = await verificationContext.RefreshTokens
            .AsNoTracking()
            .ToListAsync();

        // Two tokens in recent family + one active token.
        Assert.Equal(3, remainingTokens.Count);

        Assert.Equal(
            2,
            remainingTokens.Count(x =>
                x.FamilyId == recentFamilyId));

        Assert.DoesNotContain(
            remainingTokens,
            x => x.FamilyId == oldFamilyId);

        Assert.Equal(
            1,
            remainingTokens.Count(x =>
                x.FamilyId == activeFamilyId));
    }

    private static RefreshToken CreateRevokedToken(
        Guid userId,
        Guid familyId,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt,
        DateTimeOffset revokedAt)
    {
        var token = new RefreshToken(
            userId,
            familyId,
            GenerateTokenHash(),
            createdAt,
            expiresAt);

        token.Revoke(revokedAt);

        return token;
    }

    private static string GenerateTokenHash()
    {
        return Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));
    }
}
