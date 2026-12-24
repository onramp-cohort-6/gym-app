using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261223211233_AddCheckInsAndPoints : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "DailyPointCap",
            table: "GymSettings",
            type: "integer",
            nullable: false,
            defaultValue: 300);

        migrationBuilder.CreateTable(
            name: "CheckIns",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                CheckedInAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LocalDate = table.Column<DateOnly>(type: "date", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                RefusalReason = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                Method = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Qr"),
                Latitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                Longitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                DistanceMeters = table.Column<int>(type: "integer", nullable: true),
                CorrectedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                CorrectionReason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CheckIns", x => x.Id);
                table.CheckConstraint("CK_CheckIns_DistanceMeters", "\"DistanceMeters\" IS NULL OR \"DistanceMeters\" >= 0");
                table.CheckConstraint("CK_CheckIns_RefusalReason", "(\"Status\" = 'Refused') = (\"RefusalReason\" IS NOT NULL)");
                table.ForeignKey(
                    name: "FK_CheckIns_Users_CorrectedByUserId",
                    column: x => x.CorrectedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_CheckIns_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_CheckIns_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "DoublePointsWindows",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                EndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Multiplier = table.Column<int>(type: "integer", nullable: false, defaultValue: 2),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DoublePointsWindows", x => x.Id);
                table.CheckConstraint("CK_DoublePointsWindows_Multiplier", "\"Multiplier\" >= 1");
                table.CheckConstraint("CK_DoublePointsWindows_Period", "\"EndsAt\" > \"StartsAt\"");
                table.ForeignKey(
                    name: "FK_DoublePointsWindows_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "LeaderboardSnapshots",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                Period = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                PeriodStart = table.Column<DateOnly>(type: "date", nullable: false),
                PeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LeaderboardSnapshots", x => x.Id);
                table.CheckConstraint("CK_LeaderboardSnapshots_Period", "\"PeriodEnd\" >= \"PeriodStart\"");
                table.ForeignKey(
                    name: "FK_LeaderboardSnapshots_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "MemberPoints",
            columns: table => new
            {
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Balance = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                LifetimePoints = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                LevelNumber = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                StreakWeeks = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                BestStreakWeeks = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                StreakWeekStart = table.Column<DateOnly>(type: "date", nullable: true),
                EarnedToday = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                EarnedTodayDate = table.Column<DateOnly>(type: "date", nullable: true),
                LastCheckInDate = table.Column<DateOnly>(type: "date", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MemberPoints", x => new { x.WorkspaceId, x.UserId });
                table.CheckConstraint("CK_MemberPoints_Balance", "\"Balance\" >= 0");
                table.CheckConstraint("CK_MemberPoints_EarnedToday", "\"EarnedToday\" >= 0");
                table.CheckConstraint("CK_MemberPoints_LifetimePoints", "\"LifetimePoints\" >= 0");
                table.ForeignKey(
                    name: "FK_MemberPoints_Levels_LevelNumber",
                    column: x => x.LevelNumber,
                    principalTable: "Levels",
                    principalColumn: "LevelNumber");
                table.ForeignKey(
                    name: "FK_MemberPoints_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_MemberPoints_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PointRules",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                Points = table.Column<int>(type: "integer", nullable: false),
                IsEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PointRules", x => x.Id);
                table.CheckConstraint("CK_PointRules_Points", "\"Points\" >= 0");
                table.ForeignKey(
                    name: "FK_PointRules_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UserBadges",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                BadgeId = table.Column<Guid>(type: "uuid", nullable: false),
                AwardedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserBadges", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserBadges_Badges_BadgeId",
                    column: x => x.BadgeId,
                    principalTable: "Badges",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_UserBadges_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_UserBadges_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "LeaderboardEntries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                SnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Rank = table.Column<int>(type: "integer", nullable: false),
                Points = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LeaderboardEntries", x => x.Id);
                table.CheckConstraint("CK_LeaderboardEntries_Rank", "\"Rank\" >= 1");
                table.ForeignKey(
                    name: "FK_LeaderboardEntries_LeaderboardSnapshots_SnapshotId",
                    column: x => x.SnapshotId,
                    principalTable: "LeaderboardSnapshots",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_LeaderboardEntries_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_LeaderboardEntries_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PointTransactions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Points = table.Column<int>(type: "integer", nullable: false),
                OriginalPoints = table.Column<int>(type: "integer", nullable: true),
                Multiplier = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                Reason = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                RuleId = table.Column<Guid>(type: "uuid", nullable: true),
                SourceType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                SourceId = table.Column<Guid>(type: "uuid", nullable: true),
                AwardedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                IdempotencyKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PointTransactions", x => x.Id);
                table.CheckConstraint("CK_PointTransactions_Multiplier", "\"Multiplier\" IS NULL OR \"Multiplier\" >= 1");
                table.ForeignKey(
                    name: "FK_PointTransactions_PointRules_RuleId",
                    column: x => x.RuleId,
                    principalTable: "PointRules",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_PointTransactions_Users_AwardedByUserId",
                    column: x => x.AwardedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_PointTransactions_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_PointTransactions_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_WorkspaceMemberships_WorkspaceId_ReferredByUserId",
            table: "WorkspaceMemberships",
            columns: new[] { "WorkspaceId", "ReferredByUserId" },
            filter: "\"ReferredByUserId\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Bookings_CheckInId",
            table: "Bookings",
            column: "CheckInId");

        migrationBuilder.CreateIndex(
            name: "IX_CheckIns_CorrectedByUserId",
            table: "CheckIns",
            column: "CorrectedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_CheckIns_UserId",
            table: "CheckIns",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_CheckIns_WorkspaceId_CheckedInAt",
            table: "CheckIns",
            columns: new[] { "WorkspaceId", "CheckedInAt" });

        migrationBuilder.CreateIndex(
            name: "IX_CheckIns_WorkspaceId_UserId_CheckedInAt",
            table: "CheckIns",
            columns: new[] { "WorkspaceId", "UserId", "CheckedInAt" });

        migrationBuilder.CreateIndex(
            name: "IX_CheckIns_WorkspaceId_UserId_LocalDate",
            table: "CheckIns",
            columns: new[] { "WorkspaceId", "UserId", "LocalDate" },
            unique: true,
            filter: "\"Status\" = 'Accepted'");

        migrationBuilder.CreateIndex(
            name: "IX_DoublePointsWindows_WorkspaceId_StartsAt_EndsAt",
            table: "DoublePointsWindows",
            columns: new[] { "WorkspaceId", "StartsAt", "EndsAt" });

        migrationBuilder.CreateIndex(
            name: "IX_LeaderboardEntries_SnapshotId_Rank",
            table: "LeaderboardEntries",
            columns: new[] { "SnapshotId", "Rank" });

        migrationBuilder.CreateIndex(
            name: "IX_LeaderboardEntries_SnapshotId_UserId",
            table: "LeaderboardEntries",
            columns: new[] { "SnapshotId", "UserId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_LeaderboardEntries_UserId",
            table: "LeaderboardEntries",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaderboardEntries_WorkspaceId",
            table: "LeaderboardEntries",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaderboardSnapshots_WorkspaceId_Period_PeriodStart",
            table: "LeaderboardSnapshots",
            columns: new[] { "WorkspaceId", "Period", "PeriodStart" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_MemberPoints_LevelNumber",
            table: "MemberPoints",
            column: "LevelNumber");

        migrationBuilder.CreateIndex(
            name: "IX_MemberPoints_UserId",
            table: "MemberPoints",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_MemberPoints_WorkspaceId_LifetimePoints",
            table: "MemberPoints",
            columns: new[] { "WorkspaceId", "LifetimePoints" },
            descending: new[] { false, true });

        migrationBuilder.CreateIndex(
            name: "IX_PointRules_WorkspaceId_Code",
            table: "PointRules",
            columns: new[] { "WorkspaceId", "Code" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PointTransactions_AwardedByUserId",
            table: "PointTransactions",
            column: "AwardedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_PointTransactions_IdempotencyKey",
            table: "PointTransactions",
            column: "IdempotencyKey",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PointTransactions_RuleId",
            table: "PointTransactions",
            column: "RuleId");

        migrationBuilder.CreateIndex(
            name: "IX_PointTransactions_UserId",
            table: "PointTransactions",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_PointTransactions_WorkspaceId_OccurredAt",
            table: "PointTransactions",
            columns: new[] { "WorkspaceId", "OccurredAt" })
            .Annotation("Npgsql:IndexInclude", new[] { "UserId", "Points" });

        migrationBuilder.CreateIndex(
            name: "IX_PointTransactions_WorkspaceId_UserId_OccurredAt",
            table: "PointTransactions",
            columns: new[] { "WorkspaceId", "UserId", "OccurredAt" },
            descending: new[] { false, false, true });

        migrationBuilder.CreateIndex(
            name: "IX_UserBadges_BadgeId",
            table: "UserBadges",
            column: "BadgeId");

        migrationBuilder.CreateIndex(
            name: "IX_UserBadges_UserId",
            table: "UserBadges",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_UserBadges_WorkspaceId_UserId_BadgeId",
            table: "UserBadges",
            columns: new[] { "WorkspaceId", "UserId", "BadgeId" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Bookings_CheckIns_CheckInId",
            table: "Bookings",
            column: "CheckInId",
            principalTable: "CheckIns",
            principalColumn: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Bookings_CheckIns_CheckInId",
            table: "Bookings");

        migrationBuilder.DropTable(
            name: "CheckIns");

        migrationBuilder.DropTable(
            name: "DoublePointsWindows");

        migrationBuilder.DropTable(
            name: "LeaderboardEntries");

        migrationBuilder.DropTable(
            name: "MemberPoints");

        migrationBuilder.DropTable(
            name: "PointTransactions");

        migrationBuilder.DropTable(
            name: "UserBadges");

        migrationBuilder.DropTable(
            name: "LeaderboardSnapshots");

        migrationBuilder.DropTable(
            name: "PointRules");

        migrationBuilder.DropIndex(
            name: "IX_WorkspaceMemberships_WorkspaceId_ReferredByUserId",
            table: "WorkspaceMemberships");

        migrationBuilder.DropIndex(
            name: "IX_Bookings_CheckInId",
            table: "Bookings");

        migrationBuilder.DropColumn(
            name: "DailyPointCap",
            table: "GymSettings");
    }
}
