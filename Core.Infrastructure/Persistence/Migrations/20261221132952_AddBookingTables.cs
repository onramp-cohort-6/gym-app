using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221132952_AddBookingTables : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CoachAvailability",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                CoachUserId = table.Column<Guid>(type: "uuid", nullable: false),
                DayOfWeek = table.Column<int>(type: "integer", nullable: false),
                StartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                EndTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CoachAvailability", x => x.Id);
                table.CheckConstraint("CK_CoachAvailability_Times", "\"EndTime\" > \"StartTime\"");
                table.ForeignKey(
                    name: "FK_CoachAvailability_Users_CoachUserId",
                    column: x => x.CoachUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_CoachAvailability_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CoachTimeOff",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                CoachUserId = table.Column<Guid>(type: "uuid", nullable: false),
                StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                EndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CoachTimeOff", x => x.Id);
                table.CheckConstraint("CK_CoachTimeOff_Times", "\"EndsAt\" > \"StartsAt\"");
                table.ForeignKey(
                    name: "FK_CoachTimeOff_Users_CoachUserId",
                    column: x => x.CoachUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_CoachTimeOff_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Services",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                DurationMinutes = table.Column<int>(type: "integer", nullable: false),
                DefaultCapacity = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                RequiresCoach = table.Column<bool>(type: "boolean", nullable: false),
                RequiresApproval = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                Price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Services", x => x.Id);
                table.CheckConstraint("CK_Services_DefaultCapacity", "\"DefaultCapacity\" >= 1");
                table.CheckConstraint("CK_Services_DurationMinutes", "\"DurationMinutes\" > 0");
                table.ForeignKey(
                    name: "FK_Services_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Spaces",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                ConcurrentSessions = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                SlotMinutes = table.Column<int>(type: "integer", nullable: true),
                IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Spaces", x => x.Id);
                table.CheckConstraint("CK_Spaces_ConcurrentSessions", "\"ConcurrentSessions\" >= 1");
                table.ForeignKey(
                    name: "FK_Spaces_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "SessionSeries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                CoachUserId = table.Column<Guid>(type: "uuid", nullable: true),
                SpaceId = table.Column<Guid>(type: "uuid", nullable: true),
                DayOfWeek = table.Column<int>(type: "integer", nullable: false),
                StartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                RepeatUntil = table.Column<DateOnly>(type: "date", nullable: false),
                Capacity = table.Column<int>(type: "integer", nullable: true),
                CancelledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SessionSeries", x => x.Id);
                table.CheckConstraint("CK_SessionSeries_Capacity", "\"Capacity\" IS NULL OR \"Capacity\" >= 1");
                table.ForeignKey(
                    name: "FK_SessionSeries_Services_ServiceId",
                    column: x => x.ServiceId,
                    principalTable: "Services",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_SessionSeries_Spaces_SpaceId",
                    column: x => x.SpaceId,
                    principalTable: "Spaces",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_SessionSeries_Users_CoachUserId",
                    column: x => x.CoachUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_SessionSeries_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "SpaceHours",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                SpaceId = table.Column<Guid>(type: "uuid", nullable: false),
                DayOfWeek = table.Column<int>(type: "integer", nullable: false),
                OpensAt = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                ClosesAt = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SpaceHours", x => x.Id);
                table.CheckConstraint("CK_SpaceHours_Times", "\"ClosesAt\" > \"OpensAt\"");
                table.ForeignKey(
                    name: "FK_SpaceHours_Spaces_SpaceId",
                    column: x => x.SpaceId,
                    principalTable: "Spaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_SpaceHours_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Sessions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                CoachUserId = table.Column<Guid>(type: "uuid", nullable: true),
                SpaceId = table.Column<Guid>(type: "uuid", nullable: true),
                SeriesId = table.Column<Guid>(type: "uuid", nullable: true),
                StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                EndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Capacity = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Scheduled"),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Sessions", x => x.Id);
                table.CheckConstraint("CK_Sessions_Capacity", "\"Capacity\" >= 1");
                table.CheckConstraint("CK_Sessions_Times", "\"EndsAt\" > \"StartsAt\"");
                table.ForeignKey(
                    name: "FK_Sessions_Services_ServiceId",
                    column: x => x.ServiceId,
                    principalTable: "Services",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Sessions_SessionSeries_SeriesId",
                    column: x => x.SeriesId,
                    principalTable: "SessionSeries",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Sessions_Spaces_SpaceId",
                    column: x => x.SpaceId,
                    principalTable: "Spaces",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Sessions_Users_CoachUserId",
                    column: x => x.CoachUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Sessions_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Bookings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                MemberUserId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Requested"),
                DecidedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Source = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Member"),
                CheckInId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Bookings", x => x.Id);
                table.ForeignKey(
                    name: "FK_Bookings_Sessions_SessionId",
                    column: x => x.SessionId,
                    principalTable: "Sessions",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Bookings_Users_DecidedByUserId",
                    column: x => x.DecidedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Bookings_Users_MemberUserId",
                    column: x => x.MemberUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Bookings_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Bookings_DecidedByUserId",
            table: "Bookings",
            column: "DecidedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Bookings_MemberUserId",
            table: "Bookings",
            column: "MemberUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Bookings_SessionId_MemberUserId",
            table: "Bookings",
            columns: new[] { "SessionId", "MemberUserId" },
            unique: true,
            filter: "\"Status\" IN ('Requested', 'Approved', 'CancelRequested')");

        migrationBuilder.CreateIndex(
            name: "IX_Bookings_SessionId_Status",
            table: "Bookings",
            columns: new[] { "SessionId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_Bookings_WorkspaceId_MemberUserId",
            table: "Bookings",
            columns: new[] { "WorkspaceId", "MemberUserId" });

        migrationBuilder.CreateIndex(
            name: "IX_CoachAvailability_CoachUserId",
            table: "CoachAvailability",
            column: "CoachUserId");

        migrationBuilder.CreateIndex(
            name: "IX_CoachAvailability_WorkspaceId_CoachUserId",
            table: "CoachAvailability",
            columns: new[] { "WorkspaceId", "CoachUserId" });

        migrationBuilder.CreateIndex(
            name: "IX_CoachTimeOff_CoachUserId",
            table: "CoachTimeOff",
            column: "CoachUserId");

        migrationBuilder.CreateIndex(
            name: "IX_CoachTimeOff_WorkspaceId_CoachUserId_StartsAt",
            table: "CoachTimeOff",
            columns: new[] { "WorkspaceId", "CoachUserId", "StartsAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Services_WorkspaceId",
            table: "Services",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_Sessions_CoachUserId_StartsAt",
            table: "Sessions",
            columns: new[] { "CoachUserId", "StartsAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Sessions_SeriesId",
            table: "Sessions",
            column: "SeriesId");

        migrationBuilder.CreateIndex(
            name: "IX_Sessions_ServiceId",
            table: "Sessions",
            column: "ServiceId");

        migrationBuilder.CreateIndex(
            name: "IX_Sessions_SpaceId",
            table: "Sessions",
            column: "SpaceId");

        migrationBuilder.CreateIndex(
            name: "IX_Sessions_WorkspaceId_StartsAt",
            table: "Sessions",
            columns: new[] { "WorkspaceId", "StartsAt" });

        migrationBuilder.CreateIndex(
            name: "IX_SessionSeries_CoachUserId",
            table: "SessionSeries",
            column: "CoachUserId");

        migrationBuilder.CreateIndex(
            name: "IX_SessionSeries_ServiceId",
            table: "SessionSeries",
            column: "ServiceId");

        migrationBuilder.CreateIndex(
            name: "IX_SessionSeries_SpaceId",
            table: "SessionSeries",
            column: "SpaceId");

        migrationBuilder.CreateIndex(
            name: "IX_SessionSeries_WorkspaceId",
            table: "SessionSeries",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_SpaceHours_SpaceId_DayOfWeek",
            table: "SpaceHours",
            columns: new[] { "SpaceId", "DayOfWeek" });

        migrationBuilder.CreateIndex(
            name: "IX_SpaceHours_WorkspaceId",
            table: "SpaceHours",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_Spaces_WorkspaceId_Name",
            table: "Spaces",
            columns: new[] { "WorkspaceId", "Name" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Bookings");

        migrationBuilder.DropTable(
            name: "CoachAvailability");

        migrationBuilder.DropTable(
            name: "CoachTimeOff");

        migrationBuilder.DropTable(
            name: "SpaceHours");

        migrationBuilder.DropTable(
            name: "Sessions");

        migrationBuilder.DropTable(
            name: "SessionSeries");

        migrationBuilder.DropTable(
            name: "Services");

        migrationBuilder.DropTable(
            name: "Spaces");
    }
}
