using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228030930_AddGymHoursAmenities : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "GymAmenities",
            columns: table => new
            {
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GymAmenities", x => new { x.WorkspaceId, x.Code });
                table.ForeignKey(
                    name: "FK_GymAmenities_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "GymOpeningHours",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                DayOfWeek = table.Column<int>(type: "integer", nullable: false),
                OpensAt = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                ClosesAt = table.Column<TimeOnly>(type: "time without time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GymOpeningHours", x => x.Id);
                table.CheckConstraint("CK_GymOpeningHours_Times", "\"ClosesAt\" > \"OpensAt\"");
                table.ForeignKey(
                    name: "FK_GymOpeningHours_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_GymOpeningHours_WorkspaceId_DayOfWeek",
            table: "GymOpeningHours",
            columns: new[] { "WorkspaceId", "DayOfWeek" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "GymAmenities");

        migrationBuilder.DropTable(
            name: "GymOpeningHours");
    }
}
