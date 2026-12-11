using JobApplicationManager.API.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobApplicationManager.API.Data.Configurations;

public sealed class DashboardInsightCacheConfiguration : IEntityTypeConfiguration<DashboardInsightCache>
{
    public void Configure(EntityTypeBuilder<DashboardInsightCache> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.StatsProfileHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ResponseJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.HasIndex(x => x.UserId).IsUnique();
    }
}
