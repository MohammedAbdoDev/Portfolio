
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

        var configuredOrigins = configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>()
            ?? Array.Empty<string>();

        _allowedOrigins = configuredOrigins
            .Select(TryGetOrigin)
            .Where(origin => origin is not null)
            .Select(origin => origin!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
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
        var referer = context.Request.Headers.Referer.ToString();

        var fetchSite = context.Request.Headers["Sec-Fetch-Site"]
            .ToString();

        var apiOrigin = TryGetOrigin(
            $"{context.Request.Scheme}://{context.Request.Host}");

        var trustedOrigins = new HashSet<string>(
            _allowedOrigins,
            StringComparer.OrdinalIgnoreCase);

        if (apiOrigin is not null)
        {
            trustedOrigins.Add(apiOrigin);
        }

        var hasOrigin = !string.IsNullOrWhiteSpace(origin);
        var hasReferer = !string.IsNullOrWhiteSpace(referer);

        // Origin takes precedence. Never fall back to Referer
        // when an Origin header exists but is untrusted.
        var requestOrigin = hasOrigin
            ? TryGetOrigin(origin)
            : hasReferer
                ? TryGetOrigin(referer)
                : null;

        var isTrustedSource =
            requestOrigin is not null &&
            trustedOrigins.Contains(requestOrigin);

        // Reject cross-site requests when no trusted source
        // can be established.
        var isCrossSite =
            fetchSite.Equals(
                "cross-site",
                StringComparison.OrdinalIgnoreCase);

        var shouldReject =
            !isTrustedSource ||
            (isCrossSite && !hasOrigin && !hasReferer);

        if (shouldReject)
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

    private static string? TryGetOrigin(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            return null;
        }

        if ((uri.Scheme != Uri.UriSchemeHttp &&
             uri.Scheme != Uri.UriSchemeHttps) ||
            !string.IsNullOrEmpty(uri.UserInfo))
        {
            return null;
        }

        return uri.GetLeftPart(UriPartial.Authority);
    }

    private static bool IsSafeMethod(string method)
    {
        return HttpMethods.IsGet(method) ||
               HttpMethods.IsHead(method) ||
               HttpMethods.IsOptions(method) ||
               HttpMethods.IsTrace(method);
    }
}
