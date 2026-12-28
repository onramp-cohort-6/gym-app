using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228015741_AddComeback : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ComebackRules",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                InactiveDays = table.Column<int>(type: "integer", nullable: false),
                MinStreakWeeks = table.Column<int>(type: "integer", nullable: false),
                LookbackDays = table.Column<int>(type: "integer", nullable: false),
                CooldownDays = table.Column<int>(type: "integer", nullable: false),
                MessageTemplate = table.Column<string>(type: "text", nullable: false),
                HoldoutPercent = table.Column<int>(type: "integer", nullable: false),
                IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ComebackRules", x => x.Id);
                table.ForeignKey(
                    name: "FK_ComebackRules_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ComebackCases",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                RuleId = table.Column<Guid>(type: "uuid", nullable: false),
                DetectedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LastCheckInDate = table.Column<DateOnly>(type: "date", nullable: false),
                StudyGroup = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                ApprovedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                NotificationId = table.Column<Guid>(type: "uuid", nullable: true),
                TrackingEndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ReturnCheckInId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ComebackCases", x => x.Id);
                table.ForeignKey(
                    name: "FK_ComebackCases_CheckIns_ReturnCheckInId",
                    column: x => x.ReturnCheckInId,
                    principalTable: "CheckIns",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_ComebackCases_ComebackRules_RuleId",
                    column: x => x.RuleId,
                    principalTable: "ComebackRules",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ComebackCases_Notifications_NotificationId",
                    column: x => x.NotificationId,
                    principalTable: "Notifications",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_ComebackCases_Users_ApprovedByUserId",
                    column: x => x.ApprovedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ComebackCases_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ComebackCases_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.InsertData(
            table: "JobDefinitions",
            columns: new[] { "Id", "CronExpression", "Description", "IsEnabled", "Key", "LogRetentionDays", "MaxLogLinesPerRun", "Name", "TimeZoneId" },
            values: new object[] { new Guid("00000000-0000-0000-0000-000000001980"), "0 3 * * *", "Find members who stopped coming, using each gym's Comeback rules, and add them to the list staff approve", true, "ComebackScan", 30, 5000, "Comeback scan", "UTC" });

        migrationBuilder.CreateIndex(
            name: "IX_ComebackCases_ApprovedByUserId",
            table: "ComebackCases",
            column: "ApprovedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_ComebackCases_NotificationId",
            table: "ComebackCases",
            column: "NotificationId");

        migrationBuilder.CreateIndex(
            name: "IX_ComebackCases_OpenPerMember",
            table: "ComebackCases",
            columns: new[] { "WorkspaceId", "UserId" },
            unique: true,
            filter: "\"Status\" IN ('PendingApproval', 'Approved', 'Sent', 'Tracking')");

        migrationBuilder.CreateIndex(
            name: "IX_ComebackCases_ReturnCheckInId",
            table: "ComebackCases",
            column: "ReturnCheckInId");

        migrationBuilder.CreateIndex(
            name: "IX_ComebackCases_RuleId",
            table: "ComebackCases",
            column: "RuleId");

        migrationBuilder.CreateIndex(
            name: "IX_ComebackCases_UserId",
            table: "ComebackCases",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_ComebackCases_WorkspaceId_Status_DetectedAt",
            table: "ComebackCases",
            columns: new[] { "WorkspaceId", "Status", "DetectedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ComebackRules_WorkspaceId",
            table: "ComebackRules",
            column: "WorkspaceId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ComebackCases");

        migrationBuilder.DropTable(
            name: "ComebackRules");

        migrationBuilder.DeleteData(
            table: "JobDefinitions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001980"));
    }
}
