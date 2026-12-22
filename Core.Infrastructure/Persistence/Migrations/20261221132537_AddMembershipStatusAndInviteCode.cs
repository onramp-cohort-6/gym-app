using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221132537_AddMembershipStatusAndInviteCode : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_WorkspaceMemberships_UserId_WorkspaceId",
            table: "WorkspaceMemberships");

        migrationBuilder.DropColumn(
            name: "DmsEnabled",
            table: "MemberProfiles");

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ApprovedAt",
            table: "WorkspaceMemberships",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "ApprovedByUserId",
            table: "WorkspaceMemberships",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "ReferredByUserId",
            table: "WorkspaceMemberships",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Status",
            table: "WorkspaceMemberships",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "Active");

        // Backfill (ER v4.2): IsActive true stays Active (the column default); an inactive membership becomes Left,
        // with or without LeftAt (a Rejected row would need an approver). Runs before the partial unique index below.
        migrationBuilder.Sql("UPDATE \"WorkspaceMemberships\" SET \"Status\" = 'Left' WHERE NOT \"IsActive\";");

        migrationBuilder.AddColumn<string>(
            name: "InviteCode",
            table: "MemberProfiles",
            type: "character varying(10)",
            maxLength: 10,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "JoinRequiresApproval",
            table: "GymSettings",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.CreateIndex(
            name: "IX_WorkspaceMemberships_UserId_WorkspaceId",
            table: "WorkspaceMemberships",
            columns: new[] { "UserId", "WorkspaceId" },
            unique: true,
            filter: "\"Status\" IN ('Pending', 'Active')");

        migrationBuilder.CreateIndex(
            name: "IX_MemberProfiles_InviteCode",
            table: "MemberProfiles",
            column: "InviteCode",
            unique: true,
            filter: "\"InviteCode\" IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_WorkspaceMemberships_UserId_WorkspaceId",
            table: "WorkspaceMemberships");

        migrationBuilder.DropIndex(
            name: "IX_MemberProfiles_InviteCode",
            table: "MemberProfiles");

        migrationBuilder.DropColumn(
            name: "ApprovedAt",
            table: "WorkspaceMemberships");

        migrationBuilder.DropColumn(
            name: "ApprovedByUserId",
            table: "WorkspaceMemberships");

        migrationBuilder.DropColumn(
            name: "ReferredByUserId",
            table: "WorkspaceMemberships");

        migrationBuilder.DropColumn(
            name: "Status",
            table: "WorkspaceMemberships");

        migrationBuilder.DropColumn(
            name: "InviteCode",
            table: "MemberProfiles");

        migrationBuilder.DropColumn(
            name: "JoinRequiresApproval",
            table: "GymSettings");

        migrationBuilder.AddColumn<bool>(
            name: "DmsEnabled",
            table: "MemberProfiles",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        // Fails if a user re-joined after leaving or being rejected (two rows for one gym): the old schema cannot hold
        // that history, so remove the extra rows by hand before rolling back.
        migrationBuilder.CreateIndex(
            name: "IX_WorkspaceMemberships_UserId_WorkspaceId",
            table: "WorkspaceMemberships",
            columns: new[] { "UserId", "WorkspaceId" },
            unique: true);
    }
}
