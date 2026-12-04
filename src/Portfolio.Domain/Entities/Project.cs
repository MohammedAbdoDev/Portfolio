
using System;
using System.Linq;

namespace Portfolio.Domain.Entities;

public sealed class Project
{
    private const int MaxTitleLength = 120;
    private const int MaxSlugLength = 160;
    private const int MaxSummaryLength = 300;
    private const int MaxDescriptionLength = 20000;

    // EF Core will use this constructor when loading entities.
    private Project()
    {
    }

    public Guid Id { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Slug { get; private set; } = string.Empty;

    public string Summary { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public string? CoverImageUrl { get; private set; }

    public string? RepositoryUrl { get; private set; }

    public string? DemoUrl { get; private set; }

    public bool IsFeatured { get; private set; }

    public bool IsPublished { get; private set; }

    public int DisplayOrder { get; private set; }

    public DateTimeOffset? PublishedAtUtc { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    // Creation
    public Project(
        string title,
        string slug,
        string summary,
        string description,
        string? coverImageUrl = null,
        string? repositoryUrl = null,
        string? demoUrl = null)
    {
        Id = Guid.NewGuid();

        CreatedAtUtc = DateTimeOffset.UtcNow;

        UpdateDetails(
            title,
            slug,
            summary,
            description,
            coverImageUrl,
            repositoryUrl,
            demoUrl);
    }

    // Update project information
    public void UpdateDetails(
        string title,
        string slug,
        string summary,
        string description,
        string? coverImageUrl = null,
        string? repositoryUrl = null,
        string? demoUrl = null)
    {
        Title = ValidateRequiredText(
            title, nameof(title), MaxTitleLength);

        Slug = NormalizeSlug(slug);

        Summary = ValidateRequiredText(
            summary, nameof(summary), MaxSummaryLength);

        Description = ValidateRequiredText(
            description, nameof(description), MaxDescriptionLength);

        CoverImageUrl = NormalizeOptionalUrl(
            coverImageUrl, nameof(coverImageUrl));

        RepositoryUrl = NormalizeOptionalUrl(
            repositoryUrl, nameof(repositoryUrl));

        DemoUrl = NormalizeOptionalUrl(
            demoUrl, nameof(demoUrl));

        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Publish()
    {
        if (IsPublished)
            return;

        IsPublished = true;
        PublishedAtUtc = DateTimeOffset.UtcNow;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Unpublish()
    {
        if (!IsPublished)
            return;

        IsPublished = false;
        PublishedAtUtc = null;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void SetFeatured(bool isFeatured)
    {
        if (IsFeatured == isFeatured)
            return;

        IsFeatured = isFeatured;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void ChangeDisplayOrder(int displayOrder)
    {
        if (displayOrder < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(displayOrder),
                "Display order cannot be negative.");
        }

        DisplayOrder = displayOrder;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    private static string ValidateRequiredText(
        string value,
        string parameterName,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                $"{parameterName} is required.",
                parameterName);
        }

        var normalizedValue = value.Trim();

        if (normalizedValue.Length > maxLength)
        {
            throw new ArgumentException(
                $"{parameterName} cannot exceed {maxLength} characters.",
                parameterName);
        }

        return normalizedValue;
    }

    private static string NormalizeSlug(string slug)
    {
        var normalizedSlug = ValidateRequiredText(
            slug, nameof(slug), MaxSlugLength).ToLowerInvariant();

        if (normalizedSlug.Any(char.IsWhiteSpace))
        {
            throw new ArgumentException(
                "Slug cannot contain whitespace.",
                nameof(slug));
        }

        return normalizedSlug;
    }

    private static string? NormalizeOptionalUrl(
        string? value,
        string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var normalizedValue = value.Trim();

        if (!Uri.TryCreate(
                normalizedValue,
                UriKind.Absolute,
                out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp
                && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException(
                "URL must be a valid HTTP or HTTPS address.",
                parameterName);
        }

        return normalizedValue;
    }
}
