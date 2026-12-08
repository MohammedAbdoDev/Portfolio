
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

using FluentValidation;
using Microsoft.AspNetCore.RateLimiting;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Portfolio.Application.Abstractions;
using Portfolio.Application.Features.Auth;

namespace Portfolio.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private const string RefreshCookieName = "portfolio_refresh";

    private const string RefreshCookiePath = "/api/auth";

    private readonly IAuthService _authService;

    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IWebHostEnvironment _environment;

    public AuthController(
        IAuthService authService,
        IValidator<LoginRequest> loginValidator,
        IWebHostEnvironment environment)
    {
        _authService = authService;
        _loginValidator = loginValidator;
        _environment = environment;
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await _loginValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validation.IsValid)
        {
            var errors = validation.Errors
                .GroupBy(x => x.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(x => x.ErrorMessage).ToArray());

            return ValidationProblem(
                new ValidationProblemDetails(errors));
        }

        var result = await _authService.LoginAsync(
            request,
            cancellationToken);

        if (result is null)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid credentials",
                detail: "Email or password is incorrect.");
        }

        SetRefreshCookie(
            result.RefreshToken,
            result.RefreshTokenExpiresAtUtc);

        SetNoStoreHeaders();

        return Ok(ToResponse(result));
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth-refresh")]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(
        CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(
                RefreshCookieName,
                out var refreshToken) ||
            string.IsNullOrWhiteSpace(refreshToken))
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid refresh session");
        }

        var result = await _authService.RefreshAsync(
            refreshToken,
            cancellationToken);

        if (result is null)
        {
            DeleteRefreshCookie();

            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid refresh session",
                detail: "Please sign in again.");
        }

        SetRefreshCookie(
            result.RefreshToken,
            result.RefreshTokenExpiresAtUtc);

        SetNoStoreHeaders();

        return Ok(ToResponse(result));
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth-logout")]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        CancellationToken cancellationToken)
    {
        if (Request.Cookies.TryGetValue(
                RefreshCookieName,
                out var refreshToken) &&
            !string.IsNullOrWhiteSpace(refreshToken))
        {
            await _authService.RevokeRefreshTokenAsync(
                refreshToken,
                cancellationToken);
        }

        DeleteRefreshCookie();

        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        var userId = User.FindFirstValue(
            JwtRegisteredClaimNames.Sub);

        var email = User.FindFirstValue(
            JwtRegisteredClaimNames.Email);

        var roles = User.FindAll("role")
            .Select(x => x.Value)
            .ToArray();

        return Ok(new
        {
            UserId = userId,
            Email = email,
            Roles = roles
        });
    }

    private static object ToResponse(AuthenticationResult result)
    {
        // The refresh token is deliberately excluded.
        return new
        {
            result.UserId,
            result.Email,
            result.Roles,
            result.AccessToken,
            result.AccessTokenExpiresAtUtc
        };
    }

    private void SetRefreshCookie(
        string refreshToken,
        DateTimeOffset expiresAtUtc)
    {
        Response.Cookies.Append(
            RefreshCookieName,
            refreshToken,
            new CookieOptions
            {
                HttpOnly = true,
                Secure =
                    string.Equals(
                        _environment.EnvironmentName,
                        "Production",
                        StringComparison.OrdinalIgnoreCase)
                    || Request.IsHttps,
                SameSite = SameSiteMode.Strict,
                IsEssential = true,
                Path = RefreshCookiePath,
                Expires = expiresAtUtc
            });
    }

    private void DeleteRefreshCookie()
    {
        Response.Cookies.Delete(
            RefreshCookieName,
            new CookieOptions
            {
                HttpOnly = true,
                Secure =
                    string.Equals(
                        _environment.EnvironmentName,
                        "Production",
                        StringComparison.OrdinalIgnoreCase)
                    || Request.IsHttps,
                SameSite = SameSiteMode.Strict,
                Path = RefreshCookiePath
            });
    }

    private void SetNoStoreHeaders()
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Pragma"] = "no-cache";
    }
}
