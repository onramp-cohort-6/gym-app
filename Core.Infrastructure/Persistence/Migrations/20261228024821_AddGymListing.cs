using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228024821_AddGymListing : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Area",
            table: "GymSettings",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "City",
            table: "GymSettings",
            type: "character varying(50)",
            maxLength: 50,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsListed",
            table: "GymSettings",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "ShowPhone",
            table: "GymSettings",
            type: "boolean",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Area",
            table: "GymSettings");

        migrationBuilder.DropColumn(
            name: "City",
            table: "GymSettings");

        migrationBuilder.DropColumn(
            name: "IsListed",
            table: "GymSettings");

        migrationBuilder.DropColumn(
            name: "ShowPhone",
            table: "GymSettings");
    }
}
