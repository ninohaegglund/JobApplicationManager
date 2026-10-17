using JobApplicationManager.API.Data.Entities;
using JobApplicationManager.API.Data.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobApplicationManager.API.Data.Configurations;

public class JobApplicationConfiguration : IEntityTypeConfiguration<JobApplication>
{
    public void Configure(EntityTypeBuilder<JobApplication> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.CompanyName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.RoleTitle)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.ApplicationQuality)
            .IsRequired()
            .HasDefaultValue(ApplicationQuality.Unrated);

        builder.Property(x => x.Notes)
            .HasMaxLength(2000);

        builder.Property(x => x.ExternalJobId)
            .HasMaxLength(100);

        builder.Property(x => x.SourceUrl)
            .HasMaxLength(1000);

        builder.Property(x => x.ApplicationUrl)
            .HasMaxLength(1000);

        builder.Property(x => x.Description)
            .HasColumnType("nvarchar(max)");

        builder.Property(x => x.Location)
            .HasMaxLength(300);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.HasIndex(x => x.UserId);
    }
}
