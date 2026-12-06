
using Portfolio.Application.Features.Auth;

namespace Portfolio.Application.Abstractions;

public interface IAuthService
{
    Task<AuthenticationResult?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken);

    Task<AuthenticationResult?> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken);

    Task RevokeRefreshTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken);
}
