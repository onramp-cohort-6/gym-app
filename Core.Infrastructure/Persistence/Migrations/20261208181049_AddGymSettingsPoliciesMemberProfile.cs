using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261208181049_AddGymSettingsPoliciesMemberProfile : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ContentHiddenAt",
            table: "WorkspaceMemberships",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "HideRequestedByGym",
            table: "WorkspaceMemberships",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "HideRequestedByMember",
            table: "WorkspaceMemberships",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "LeftAt",
            table: "WorkspaceMemberships",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "GymPolicies",
            columns: table => new
            {
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                AdminsCanManageRoles = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                MembersSeeSameLevel = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                MembersSeeHigherLevel = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                MembersSeeLowerLevel = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GymPolicies", x => x.WorkspaceId);
                table.ForeignKey(
                    name: "FK_GymPolicies_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "GymSettings",
            columns: table => new
            {
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                JoinCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                JoinCodeActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                CheckInQrToken = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Latitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                Longitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                CheckInRadiusMeters = table.Column<int>(type: "integer", nullable: false, defaultValue: 150),
                Address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                DeclineWaitDays = table.Column<int>(type: "integer", nullable: false, defaultValue: 14),
                PartnerRequestExpiryDays = table.Column<int>(type: "integer", nullable: false, defaultValue: 7)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GymSettings", x => x.WorkspaceId);
                table.ForeignKey(
                    name: "FK_GymSettings_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "MemberProfiles",
            columns: table => new
            {
                WorkspaceMembershipId = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                MemberNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                Bio = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                Goals = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                ExperienceLevel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                PreferredTimes = table.Column<string>(type: "jsonb", nullable: true),
                LookingForPartner = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                DmsEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                ShowOnLeaderboard = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MemberProfiles", x => x.WorkspaceMembershipId);
                table.ForeignKey(
                    name: "FK_MemberProfiles_WorkspaceMemberships_WorkspaceMembershipId",
                    column: x => x.WorkspaceMembershipId,
                    principalTable: "WorkspaceMemberships",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_GymSettings_CheckInQrToken",
            table: "GymSettings",
            column: "CheckInQrToken",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_GymSettings_JoinCode",
            table: "GymSettings",
            column: "JoinCode",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_MemberProfiles_WorkspaceId",
            table: "MemberProfiles",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_MemberProfiles_WorkspaceId_MemberNumber",
            table: "MemberProfiles",
            columns: new[] { "WorkspaceId", "MemberNumber" },
            unique: true,
            filter: "\"MemberNumber\" IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "GymPolicies");

        migrationBuilder.DropTable(
            name: "GymSettings");

        migrationBuilder.DropTable(
            name: "MemberProfiles");

        migrationBuilder.DropColumn(
            name: "ContentHiddenAt",
            table: "WorkspaceMemberships");

        migrationBuilder.DropColumn(
            name: "HideRequestedByGym",
            table: "WorkspaceMemberships");

        migrationBuilder.DropColumn(
            name: "HideRequestedByMember",
            table: "WorkspaceMemberships");

        migrationBuilder.DropColumn(
            name: "LeftAt",
            table: "WorkspaceMemberships");
    }
}
