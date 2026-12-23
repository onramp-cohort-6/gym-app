using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261222194556_AddLevelsAndBadges : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Badges",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                IconKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Badges", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Levels",
            columns: table => new
            {
                LevelNumber = table.Column<int>(type: "integer", nullable: false),
                Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                MinLifetimePoints = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Levels", x => x.LevelNumber);
            });

        migrationBuilder.InsertData(
            table: "Badges",
            columns: new[] { "Id", "Code", "Description", "IconKey", "Name" },
            values: new object[,]
            {
                { new Guid("00000000-0000-0000-0000-000000001301"), "FirstStep", "Complete your first check-in at the gym.", "badge-firststep", "First Step" },
                { new Guid("00000000-0000-0000-0000-000000001302"), "Regular", "Train at least 3 times a week, 4 weeks in a row.", "badge-regular", "Regular" },
                { new Guid("00000000-0000-0000-0000-000000001303"), "IronHabit", "Train at least 3 times a week, 12 weeks in a row.", "badge-ironhabit", "Iron Habit" },
                { new Guid("00000000-0000-0000-0000-000000001304"), "Comeback", "Return to regular training after a break of 14 days or more.", "badge-comeback", "Comeback" },
                { new Guid("00000000-0000-0000-0000-000000001305"), "TrainingBuddy", "Train together with a matched partner.", "badge-trainingbuddy", "Training Buddy" },
                { new Guid("00000000-0000-0000-0000-000000001306"), "Recruiter", "Bring a new member to the gym with your invite code.", "badge-recruiter", "Recruiter" },
                { new Guid("00000000-0000-0000-0000-000000001307"), "Challenger", "Complete a gym challenge.", "badge-challenger", "Challenger" },
                { new Guid("00000000-0000-0000-0000-000000001308"), "Podium", "Finish in the top 3 of a gym challenge.", "badge-podium", "Podium" }
            });

        migrationBuilder.InsertData(
            table: "Levels",
            columns: new[] { "LevelNumber", "MinLifetimePoints", "Name" },
            values: new object[,]
            {
                { 1, 0, "Rookie" },
                { 2, 500, "Starter" },
                { 3, 2000, "Committed" },
                { 4, 4500, "Iron Regular" },
                { 5, 7500, "Gym Veteran" },
                { 6, 12000, "Club Captain" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_Badges_Code",
            table: "Badges",
            column: "Code",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Badges");

        migrationBuilder.DropTable(
            name: "Levels");
    }
}
