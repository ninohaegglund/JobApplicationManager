using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationManager.API.Migrations
{
    /// <inheritdoc />
    public partial class AddUserSkillProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserSkillProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Headline = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    TargetRoles = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    TechnicalSkills = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    ProjectsAndExperience = table.Column<string>(type: "nvarchar(max)", maxLength: 12000, nullable: false),
                    PreferredLocations = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Languages = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSkillProfiles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserSkillProfiles_UserId",
                table: "UserSkillProfiles",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserSkillProfiles");
        }
    }
}
