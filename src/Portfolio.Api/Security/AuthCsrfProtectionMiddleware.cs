
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Portfolio.Api.Security;

public sealed class AuthCsrfProtectionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly HashSet<string> _allowedOrigins;
    private readonly ILogger<AuthCsrfProtectionMiddleware> _logger;

    public AuthCsrfProtectionMiddleware(
        RequestDelegate next,
        IConfiguration configuration,
        ILogger<AuthCsrfProtectionMiddleware> logger)
    {
        _next = next;
        _logger = logger;

        _allowedOrigins = configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>()
            ?.ToHashSet(StringComparer.OrdinalIgnoreCase)
            ?? new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api/auth") ||
            IsSafeMethod(context.Request.Method))
        {
            await _next(context);
            return;
        }

        var origin = context.Request.Headers.Origin.ToString();

        var fetchSite = context.Request.Headers["Sec-Fetch-Site"]
            .ToString();

        var apiOrigin =
            $"{context.Request.Scheme}://{context.Request.Host}";

        var hasOrigin =
            !string.IsNullOrWhiteSpace(origin);

        var isTrustedOrigin =
            hasOrigin &&
            (
                string.Equals(
                    origin,
                    apiOrigin,
                    StringComparison.OrdinalIgnoreCase)
                ||
                _allowedOrigins.Contains(origin)
            );

        var isCrossSiteOrSameSite =
            fetchSite.Equals(
                "cross-site",
                StringComparison.OrdinalIgnoreCase)
            ||
            fetchSite.Equals(
                "same-site",
                StringComparison.OrdinalIgnoreCase);

        var untrustedOrigin =
            hasOrigin && !isTrustedOrigin;

        var untrustedFetch =
            !hasOrigin && isCrossSiteOrSameSite;

        if (untrustedOrigin || untrustedFetch)
        {
            _logger.LogWarning(
                "CSRF request rejected. " +
                "Path: {RequestPath}, Method: {RequestMethod}, " +
                "FetchSite: {FetchSite}, TraceId: {TraceId}",
                context.Request.Path.Value,
                context.Request.Method,
                fetchSite,
                context.TraceIdentifier);

            await Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Cross-site request rejected",
                detail: "The request origin is not trusted."
            ).ExecuteAsync(context);

            return;
        }

        await _next(context);
    }

    private static bool IsSafeMethod(string method)
    {
        return HttpMethods.IsGet(method) ||
               HttpMethods.IsHead(method) ||
               HttpMethods.IsOptions(method) ||
               HttpMethods.IsTrace(method);
    }
}
