
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using Portfolio.Application.Abstractions;
using Portfolio.Application.Features.Auth;
using Portfolio.Infrastructure.Persistence;

namespace Portfolio.Infrastructure.Identity;

public sealed class IdentityAuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _context;
    private readonly JwtOptions _jwtOptions;
    private readonly ILogger<IdentityAuthService> _logger;
    private readonly byte[] _signingKey;

    public IdentityAuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext context,
        IOptions<JwtOptions> jwtOptions,
        ILogger<IdentityAuthService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _jwtOptions = jwtOptions.Value;
        _logger = logger;

        _signingKey = Convert.FromBase64String(
            _jwtOptions.SigningKey);
    }

    // =====================================================
    // Login
    // =====================================================

    public async Task<AuthenticationResult?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = request.Email.Trim();

        var user = await _userManager.FindByEmailAsync(email);

        // Keep the API response identical for unknown email
        // and incorrect password.
        if (user is null)
        {
            _logger.LogWarning(
                "Login rejected because the account was not found.");

            return null;
        }

        var signInResult =
            await _signInManager.CheckPasswordSignInAsync(
                user,
                request.Password,
                lockoutOnFailure: true);

        if (!signInResult.Succeeded)
        {
            if (signInResult.IsLockedOut)
            {
                _logger.LogWarning(
                    "Login rejected because the account is locked. UserId: {UserId}",
                    user.Id);
            }
            else
            {
                _logger.LogWarning(
                    "Login rejected due to invalid credentials or sign-in policy. " +
                    "UserId: {UserId}, IsNotAllowed: {IsNotAllowed}, " +
                    "RequiresTwoFactor: {RequiresTwoFactor}",
                    user.Id,
                    signInResult.IsNotAllowed,
                    signInResult.RequiresTwoFactor);
            }

            return null;
        }

        var now = DateTimeOffset.UtcNow;

        // Each login creates an independent session family.
        var familyId = Guid.NewGuid();

        var refreshToken = CreateRefreshToken(
            user.Id,
            familyId,
            now);

        // Generate the response before persisting the token.
        var authenticationResult =
            await CreateAuthenticationResultAsync(
                user,
                refreshToken.RawToken,
                refreshToken.Entity.ExpiresAtUtc,
                now);

        _context.RefreshTokens.Add(refreshToken.Entity);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "User login succeeded. UserId: {UserId}, SessionFamilyId: {FamilyId}",
            user.Id,
            familyId);

        return authenticationResult;
    }

    // =====================================================
    // Refresh
    // =====================================================

    public async Task<AuthenticationResult?> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            _logger.LogDebug(
                "Refresh rejected because no token was provided.");

            return null;
        }

        var tokenHash = HashToken(refreshToken);

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            var storedToken = await _context.RefreshTokens
                .SingleOrDefaultAsync(
                    x => x.TokenHash == tokenHash,
                    cancellationToken);

            if (storedToken is null)
            {
                _logger.LogWarning(
                    "Refresh rejected because the token was not found.");

                await transaction.RollbackAsync(cancellationToken);

                return null;
            }

            var now = DateTimeOffset.UtcNow;

            // -------------------------------------------------
            // Reuse Detection
            // -------------------------------------------------

            if (storedToken.RevokedAtUtc.HasValue)
            {
                // A replacement hash indicates that this token
                // was revoked because it was rotated previously.
                //
                // Only this situation is treated as token reuse.

                if (!string.IsNullOrWhiteSpace(
                    storedToken.ReplacedByTokenHash))
                {
                    var revokedCount =
                        await RevokeActiveFamilyTokensAsync(
                            storedToken.UserId,
                            storedToken.FamilyId,
                            now,
                            cancellationToken);

                    await transaction.CommitAsync(cancellationToken);

                    _logger.LogWarning(
                        "Refresh token reuse detected. " +
                        "Revoked {RevokedTokenCount} active token(s). " +
                        "UserId: {UserId}, SessionFamilyId: {FamilyId}",
                        revokedCount,
                        storedToken.UserId,
                        storedToken.FamilyId);
                }
                else
                {
                    // Token was revoked by logout or expiration.
                    // Do not revoke other sessions.
                    await transaction.RollbackAsync(cancellationToken);

                    _logger.LogInformation(
                        "Refresh rejected because the token was already revoked. " +
                        "UserId: {UserId}, SessionFamilyId: {FamilyId}",
                        storedToken.UserId,
                        storedToken.FamilyId);
                }

                return null;
            }

            // -------------------------------------------------
            // Expiration
            // -------------------------------------------------

            if (storedToken.ExpiresAtUtc <= now)
            {
                storedToken.Revoke(now);

                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                _logger.LogInformation(
                    "Expired refresh token was revoked. " +
                    "UserId: {UserId}, SessionFamilyId: {FamilyId}",
                    storedToken.UserId,
                    storedToken.FamilyId);

                return null;
            }

            // -------------------------------------------------
            // User Validation
            // -------------------------------------------------

            var user = await _userManager.FindByIdAsync(
                storedToken.UserId.ToString());

            if (user is null ||
                await _userManager.IsLockedOutAsync(user))
            {
                storedToken.Revoke(now);

                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                _logger.LogWarning(
                    "Refresh rejected because the associated account " +
                    "was unavailable or locked. UserId: {UserId}",
                    storedToken.UserId);

                return null;
            }

            // -------------------------------------------------
            // Rotation
            // -------------------------------------------------

            // Preserve the existing session family.
            var nextRefreshToken = CreateRefreshToken(
                user.Id,
                storedToken.FamilyId,
                now);

            var authenticationResult =
                await CreateAuthenticationResultAsync(
                    user,
                    nextRefreshToken.RawToken,
                    nextRefreshToken.Entity.ExpiresAtUtc,
                    now);

            // Revoke the old token and link its replacement.
            storedToken.Revoke(
                now,
                nextRefreshToken.Entity.TokenHash);

            _context.RefreshTokens.Add(
                nextRefreshToken.Entity);

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Refresh token rotated successfully. " +
                "UserId: {UserId}, SessionFamilyId: {FamilyId}",
                user.Id,
                storedToken.FamilyId);

            return authenticationResult;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another request updated the same token first.
            await transaction.RollbackAsync(cancellationToken);

            _logger.LogWarning(
                "Concurrent refresh update detected. " +
                "Checking whether the token was reused.");

            // Remove stale tracked entities before rechecking.
            _context.ChangeTracker.Clear();

            // If the token was successfully rotated by another
            // request, treat this request as a replay.
            await RevokeFamilyIfRotatedTokenWasReusedAsync(
                tokenHash,
                cancellationToken);

            return null;
        }
    }

    // =====================================================
    // Logout / Revoke Session
    // =====================================================

    public async Task RevokeRefreshTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            _logger.LogDebug(
                "Logout completed without a refresh token.");

            return;
        }

        var tokenHash = HashToken(refreshToken);

        var storedToken = await _context.RefreshTokens
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.TokenHash == tokenHash,
                cancellationToken);

        if (storedToken is null)
        {
            _logger.LogInformation(
                "Logout requested with an unknown refresh token.");

            return;
        }

        // Revoke every active token belonging to this session.
        // Other device sessions remain unaffected.
        var revokedCount =
            await RevokeActiveFamilyTokensAsync(
                storedToken.UserId,
                storedToken.FamilyId,
                DateTimeOffset.UtcNow,
                cancellationToken);

        _logger.LogInformation(
            "Refresh session revoked. " +
            "UserId: {UserId}, SessionFamilyId: {FamilyId}, " +
            "RevokedTokenCount: {RevokedTokenCount}",
            storedToken.UserId,
            storedToken.FamilyId,
            revokedCount);
    }

    // =====================================================
    // Revoke Active Tokens In One Session Family
    // =====================================================

    private Task<int> RevokeActiveFamilyTokensAsync(
        Guid userId,
        Guid familyId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        return _context.RefreshTokens
            .Where(x =>
                x.UserId == userId &&
                x.FamilyId == familyId &&
                x.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.RevokedAtUtc,
                        (DateTimeOffset?)now)
                    .SetProperty(
                        x => x.Version,
                        x => x.Version + 1L),
                cancellationToken);
    }

    // =====================================================
    // Handle Concurrent Refresh Reuse
    // =====================================================

    private async Task RevokeFamilyIfRotatedTokenWasReusedAsync(
        string tokenHash,
        CancellationToken cancellationToken)
    {
        // Read the latest committed state.
        var storedToken = await _context.RefreshTokens
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.TokenHash == tokenHash,
                cancellationToken);

        if (storedToken is null ||
            !storedToken.RevokedAtUtc.HasValue ||
            string.IsNullOrWhiteSpace(
                storedToken.ReplacedByTokenHash))
        {
            return;
        }

        // Only revoke the session family that contains this token.
        var revokedCount =
            await RevokeActiveFamilyTokensAsync(
                storedToken.UserId,
                storedToken.FamilyId,
                DateTimeOffset.UtcNow,
                cancellationToken);

        _logger.LogWarning(
            "Concurrent refresh reuse confirmed. " +
            "Revoked {RevokedTokenCount} active token(s). " +
            "UserId: {UserId}, SessionFamilyId: {FamilyId}",
            revokedCount,
            storedToken.UserId,
            storedToken.FamilyId);
    }

    // =====================================================
    // Create Refresh Token
    // =====================================================

    private (
        string RawToken,
        RefreshToken Entity
    ) CreateRefreshToken(
        Guid userId,
        Guid familyId,
        DateTimeOffset now)
    {
        var rawToken = WebEncoders.Base64UrlEncode(
            RandomNumberGenerator.GetBytes(64));

        var tokenHash = HashToken(rawToken);

        var expiresAt = now.AddDays(
            _jwtOptions.RefreshTokenDays);

        var entity = new RefreshToken(
            userId,
            familyId,
            tokenHash,
            now,
            expiresAt);

        return (rawToken, entity);
    }

    // =====================================================
    // Create Authentication Result / JWT
    // =====================================================

    private async Task<AuthenticationResult>
        CreateAuthenticationResultAsync(
            ApplicationUser user,
            string rawRefreshToken,
            DateTimeOffset refreshTokenExpiresAt,
            DateTimeOffset now)
    {
        var roles = await _userManager.GetRolesAsync(user);

        var accessTokenExpiresAt = now.AddMinutes(
            _jwtOptions.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(
                JwtRegisteredClaimNames.Sub,
                user.Id.ToString()),

            new(
                JwtRegisteredClaimNames.Email,
                user.Email ?? string.Empty),

            new(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString("N")),

            new(
                JwtRegisteredClaimNames.Iat,
                now.ToUnixTimeSeconds().ToString(),
                ClaimValueTypes.Integer64)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim("role", role));
        }

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(_signingKey),
            SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: accessTokenExpiresAt.UtcDateTime,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler()
            .WriteToken(jwt);

        return new AuthenticationResult(
            user.Id,
            user.Email ?? string.Empty,
            roles.ToArray(),
            accessToken,
            accessTokenExpiresAt,
            rawRefreshToken,
            refreshTokenExpiresAt);
    }

    // =====================================================
    // Hash Refresh Token
    // =====================================================

    private static string HashToken(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);

        var hash = SHA256.HashData(bytes);

        return Convert.ToHexString(hash);
    }
}
