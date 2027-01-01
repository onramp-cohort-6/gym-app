using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261230233252_AddCoachPlans : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CoachPlans",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Goal = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                Summary = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Draft"),
                TraceId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CoachPlans", x => x.Id);
                table.ForeignKey(
                    name: "FK_CoachPlans_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_CoachPlans_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CoachPlanItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                PlanId = table.Column<Guid>(type: "uuid", nullable: false),
                SortOrder = table.Column<int>(type: "integer", nullable: false),
                ServiceId = table.Column<Guid>(type: "uuid", nullable: true),
                SessionId = table.Column<Guid>(type: "uuid", nullable: true),
                BookingId = table.Column<Guid>(type: "uuid", nullable: true),
                Note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CoachPlanItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_CoachPlanItems_Bookings_BookingId",
                    column: x => x.BookingId,
                    principalTable: "Bookings",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_CoachPlanItems_CoachPlans_PlanId",
                    column: x => x.PlanId,
                    principalTable: "CoachPlans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_CoachPlanItems_Services_ServiceId",
                    column: x => x.ServiceId,
                    principalTable: "Services",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_CoachPlanItems_Sessions_SessionId",
                    column: x => x.SessionId,
                    principalTable: "Sessions",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_CoachPlanItems_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CoachPlanItems_BookingId",
            table: "CoachPlanItems",
            column: "BookingId");

        migrationBuilder.CreateIndex(
            name: "IX_CoachPlanItems_PlanId_SortOrder",
            table: "CoachPlanItems",
            columns: new[] { "PlanId", "SortOrder" });

        migrationBuilder.CreateIndex(
            name: "IX_CoachPlanItems_ServiceId",
            table: "CoachPlanItems",
            column: "ServiceId");

        migrationBuilder.CreateIndex(
            name: "IX_CoachPlanItems_SessionId",
            table: "CoachPlanItems",
            column: "SessionId");

        migrationBuilder.CreateIndex(
            name: "IX_CoachPlanItems_WorkspaceId",
            table: "CoachPlanItems",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_CoachPlans_UserId",
            table: "CoachPlans",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_CoachPlans_WorkspaceId_UserId_CreatedAt",
            table: "CoachPlans",
            columns: new[] { "WorkspaceId", "UserId", "CreatedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CoachPlanItems");

        migrationBuilder.DropTable(
            name: "CoachPlans");
    }
}
