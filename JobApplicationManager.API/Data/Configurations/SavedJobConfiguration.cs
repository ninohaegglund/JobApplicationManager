using JobApplicationManager.API.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobApplicationManager.API.Data.Configurations;

public class SavedJobConfiguration : IEntityTypeConfiguration<SavedJob>
{
    public void Configure(EntityTypeBuilder<SavedJob> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ExternalJobId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Headline)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.EmployerName)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(x => x.Description)
            .HasColumnType("nvarchar(max)");

        builder.Property(x => x.DescriptionFormatted)
            .HasColumnType("nvarchar(max)");

        builder.Property(x => x.MatchReasonsJson)
            .HasColumnType("nvarchar(max)");

        builder.HasIndex(x => new { x.UserId, x.ExternalJobId })
            .IsUnique();

        builder.HasIndex(x => x.UserId);
    }
}
