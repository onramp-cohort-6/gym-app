using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227141040_AddNotificationEntity : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "EntityId",
            table: "Notifications",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "EntityType",
            table: "Notifications",
            type: "character varying(50)",
            maxLength: 50,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "EntityId",
            table: "Notifications");

        migrationBuilder.DropColumn(
            name: "EntityType",
            table: "Notifications");
    }
}
