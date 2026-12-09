using JobApplicationManager.API.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobApplicationManager.API.Data.Configurations;

public class UserSkillProfileConfiguration : IEntityTypeConfiguration<UserSkillProfile>
{
    public void Configure(EntityTypeBuilder<UserSkillProfile> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Headline).HasMaxLength(300);
        builder.Property(x => x.TargetRoles).HasMaxLength(2000);
        builder.Property(x => x.TechnicalSkills).HasMaxLength(5000);
        builder.Property(x => x.ProjectsAndExperience).HasMaxLength(12000);
        builder.Property(x => x.PreferredLocations).HasMaxLength(2000);
        builder.Property(x => x.Languages).HasMaxLength(1000);
        builder.HasIndex(x => x.UserId).IsUnique();
    }
}
