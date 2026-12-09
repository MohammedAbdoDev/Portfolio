
using Portfolio.Application.Abstractions;
using Portfolio.Application.Abstractions.Persistence;
using Portfolio.Application.Features.Projects;
using Portfolio.Application.Features.Projects.Services;
using Portfolio.Application.Features.Projects.Validators;

using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.DataProtection;
using Portfolio.Application.Features.Contact;


using Portfolio.Api.ExceptionHandling;
using Portfolio.Api.Security;
using Portfolio.Infrastructure.Identity;
using Portfolio.Infrastructure.Persistence;
using Portfolio.Infrastructure.Persistence.Repositories;

using FluentValidation;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

using System.Globalization;
using System.Threading.RateLimiting;

using Microsoft.AspNetCore.RateLimiting;

// =====================================================
// Application Builder
// =====================================================

var builder = WebApplication.CreateBuilder(args);

// =====================================================
// Controllers
// =====================================================

builder.Services.AddControllers();


// =====================================================
// CORS
// =====================================================

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()
    ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins);
        }

        policy
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .WithExposedHeaders("Retry-After");
    });
});

// =====================================================
// Database
// =====================================================

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// =====================================================
// Repositories
// =====================================================

// Repositories

builder.Services.AddScoped<IProjectRepository, ProjectRepository>();

builder.Services.AddScoped<
    IContactMessageRepository,
    ContactMessageRepository>();

// =====================================================
// Application Services
// =====================================================

builder.Services.AddScoped<ProjectService>();

builder.Services.AddScoped<ContactMessageService>();

builder.Services.AddScoped<
    IProjectQueryService,
    ProjectQueryService>();

builder.Services.AddScoped<
    IAuthService,
    IdentityAuthService>();

// =====================================================
// FluentValidation
// =====================================================

builder.Services.AddValidatorsFromAssemblyContaining<
    CreateProjectRequestValidator>();

// =====================================================
// Error Handling
// =====================================================

builder.Services.AddProblemDetails();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// =====================================================
// Data Protection
// =====================================================

var dataProtectionBuilder = builder.Services
    .AddDataProtection()
    .SetApplicationName("Portfolio.Api");

var keysPath = builder.Configuration["DataProtection:KeysPath"];

if (!string.IsNullOrWhiteSpace(keysPath))
{
    dataProtectionBuilder.PersistKeysToFileSystem(
        new System.IO.DirectoryInfo(keysPath));
}

// =====================================================
// ASP.NET Core Identity
// =====================================================

builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    // Password Policy
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;

    // User Settings
    options.User.RequireUniqueEmail = true;

    // Sign-in Settings
    options.SignIn.RequireConfirmedEmail = false;

    // Account Lockout
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan =
        TimeSpan.FromMinutes(15);
})
.AddRoles<IdentityRole<Guid>>()
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddSignInManager()
.AddDefaultTokenProviders();


// =====================================================
// JWT Options Configuration
// =====================================================

builder.Services
    .AddOptions<JwtOptions>()
    .Bind(
        builder.Configuration.GetSection(
            JwtOptions.SectionName))
    .Validate(
        options =>
            !string.IsNullOrWhiteSpace(options.Issuer),
        "JWT Issuer is missing.")
    .Validate(
        options =>
            !string.IsNullOrWhiteSpace(options.Audience),
        "JWT Audience is missing.")
    .Validate(
        options =>
        {
            if (string.IsNullOrWhiteSpace(options.SigningKey))
                return false;

            try
            {
                return Convert.FromBase64String(
                    options.SigningKey).Length >= 32;
            }
            catch (FormatException)
            {
                return false;
            }
        },
        "JWT SigningKey must be valid Base64 and contain at least 32 bytes.")
    .Validate(
        options =>
            options.AccessTokenMinutes > 0 &&
            options.RefreshTokenDays > 0,
        "JWT token lifetimes must be greater than zero.")
    .ValidateOnStart();

// =====================================================
// Authentication - JWT Bearer
// =====================================================

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        // Read configuration when JWT options are created,
        // not during the initial WebApplicationBuilder setup.

        var jwtSettings = builder.Configuration
            .GetSection(JwtOptions.SectionName)
            .Get<JwtOptions>()
            ?? throw new InvalidOperationException(
                "JWT configuration is missing.");

        var signingKeyBytes = Convert.FromBase64String(
            jwtSettings.SigningKey);

        options.MapInboundClaims = false;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,

                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey =
                    new SymmetricSecurityKey(signingKeyBytes),

                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30),

                NameClaimType = "sub",
                RoleClaimType = "role"
            };
    });



// =====================================================
// Rate Limiting
// =====================================================

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    // ---------------------------------------------
    // Login: 5 requests per IP per minute
    // ---------------------------------------------

    options.AddPolicy("auth-login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                httpContext.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                AutoReplenishment = true,
                QueueLimit = 0
            }));

    // ---------------------------------------------
    // Refresh: 20 requests per IP per minute
    // ---------------------------------------------

    options.AddPolicy("auth-refresh", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                httpContext.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                AutoReplenishment = true,
                QueueLimit = 0
            }));

    // ---------------------------------------------
    // Logout: 10 requests per IP per minute
    // ---------------------------------------------

    options.AddPolicy("auth-logout", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                httpContext.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                AutoReplenishment = true,
                QueueLimit = 0
            }));

    // ---------------------------------------------
    // Rejected Request Response
    // ---------------------------------------------



    options.OnRejected = async (context, cancellationToken) =>
    {
        var httpContext = context.HttpContext;

        var logger = httpContext.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Portfolio.Api.Security.RateLimiting");

        var policyName = httpContext.GetEndpoint()?
            .Metadata
            .GetMetadata<EnableRateLimitingAttribute>()?
            .PolicyName ?? "unknown";

        logger.LogWarning(
            "Rate limit exceeded. " +
            "Policy: {PolicyName}, Path: {RequestPath}, " +
            "TraceId: {TraceId}",
            policyName,
            httpContext.Request.Path.Value,
            httpContext.TraceIdentifier);

        if (context.Lease.TryGetMetadata(
            MetadataName.RetryAfter,
            out var retryAfter))
        {
            httpContext.Response.Headers["Retry-After"] =
                Math.Ceiling(retryAfter.TotalSeconds)
                    .ToString(CultureInfo.InvariantCulture);
        }

        await Results.Problem(
            statusCode: StatusCodes.Status429TooManyRequests,
            title: "Too many requests",
            detail: "Too many requests. Please try again later.",
            type: "https://tools.ietf.org/html/rfc6585#section-4"
        ).ExecuteAsync(httpContext);
    };


    // ---------------------------------------------
    // Contact: 3 requests per IP per 10 minutes
    // ---------------------------------------------

    options.AddPolicy("contact-submit", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                httpContext.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(10),
                AutoReplenishment = true,
                QueueLimit = 0
            }));



});


// =====================================================
// Authorization
// =====================================================

builder.Services.AddAuthorization();

// =====================================================
// Refresh Token Cleanup
// =====================================================

builder.Services
    .AddOptions<RefreshTokenCleanupOptions>()
    .Bind(
        builder.Configuration.GetSection(
            RefreshTokenCleanupOptions.SectionName))
    .Validate(
        options => options.IntervalHours > 0,
        "Cleanup interval must be greater than zero.")
    .Validate(
        options => options.RetentionDays >= 30,
        "Refresh token retention must be at least 30 days.")
    .Validate(
        options => options.BatchSize > 0 &&
                   options.BatchSize <= 5000,
        "Cleanup batch size must be between 1 and 5000.")
    .ValidateOnStart();

// Do not run background cleanup inside integration tests.
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddHostedService<
        RefreshTokenCleanupService>();
}
// =====================================================
// Build Application
// =====================================================

var app = builder.Build();

// =====================================================
// HTTP Request Pipeline
// =====================================================

app.UseExceptionHandler();

if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}

app.UseRouting();

app.UseCors();

app.UseMiddleware<AuthCsrfProtectionMiddleware>();


app.UseRateLimiter();

app.UseAuthentication();

app.UseAuthorization();

// =====================================================
// Endpoints
// =====================================================

app.MapControllers();

// =====================================================
// Run Application
// =====================================================

app.Run();

// Required for WebApplicationFactory Integration Tests
public partial class Program
{
}
