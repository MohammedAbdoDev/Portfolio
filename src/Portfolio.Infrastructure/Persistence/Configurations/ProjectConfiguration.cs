
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Portfolio.Domain.Entities;

namespace Portfolio.Infrastructure.Persistence.Configurations;

public sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("Projects");

        // Primary Key
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .ValueGeneratedNever();

        // Required Properties
        builder.Property(p => p.Title)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(p => p.Slug)
            .HasMaxLength(160)
            .IsRequired();

        builder.Property(p => p.Summary)
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(p => p.Description)
            .HasColumnType("nvarchar(max)")
            .IsRequired();

        // Optional URLs and Images
        builder.Property(p => p.CoverImageUrl)
            .HasMaxLength(2048);

        builder.Property(p => p.RepositoryUrl)
            .HasMaxLength(2048);

        builder.Property(p => p.DemoUrl)
            .HasMaxLength(2048);

        // Boolean Properties
        builder.Property(p => p.IsFeatured)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(p => p.IsPublished)
            .HasDefaultValue(false)
            .IsRequired();

        // Display Order
        builder.Property(p => p.DisplayOrder)
            .HasDefaultValue(0)
            .IsRequired();

        // Date Properties
        builder.Property(p => p.PublishedAtUtc)
            .HasColumnType("datetimeoffset(7)");

        builder.Property(p => p.CreatedAtUtc)
            .HasColumnType("datetimeoffset(7)")
            .IsRequired();

        builder.Property(p => p.UpdatedAtUtc)
            .HasColumnType("datetimeoffset(7)")
            .IsRequired();

        // Unique Slug
        builder.HasIndex(p => p.Slug)
            .IsUnique()
            .HasDatabaseName("UX_Projects_Slug");

        // Useful index for published projects ordered by display order
        builder.HasIndex(p => new { p.IsPublished, p.DisplayOrder })
            .HasDatabaseName("IX_Projects_IsPublished_DisplayOrder");
    }
}
