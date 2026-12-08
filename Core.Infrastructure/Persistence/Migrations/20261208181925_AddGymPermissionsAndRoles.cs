using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261208181925_AddGymPermissionsAndRoles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            table: "Permissions",
            columns: new[] { "Id", "CreatedAt", "CreatedBy", "Description", "Name", "UpdatedAt", "UpdatedBy" },
            values: new object[,]
            {
                { new Guid("00000000-0000-0000-0000-000000001201"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Accept, reject or enter member check-ins", "checkin.manage", null, null },
                { new Guid("00000000-0000-0000-0000-000000001202"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Give or take staff points (Manager and Admin only)", "points.adjust", null, null },
                { new Guid("00000000-0000-0000-0000-000000001203"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Manage point rules and double-points windows", "points.rules.manage", null, null },
                { new Guid("00000000-0000-0000-0000-000000001204"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Create and run challenges", "challenges.manage", null, null },
                { new Guid("00000000-0000-0000-0000-000000001205"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Manage shop categories and items", "shop.manage", null, null },
                { new Guid("00000000-0000-0000-0000-000000001206"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Handle shop reservations", "shop.fulfil", null, null },
                { new Guid("00000000-0000-0000-0000-000000001207"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Manage services, spaces and session series", "services.manage", null, null },
                { new Guid("00000000-0000-0000-0000-000000001208"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Approve or decline bookings", "bookings.manage", null, null },
                { new Guid("00000000-0000-0000-0000-000000001209"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Manage own coach availability and time off", "availability.manage", null, null },
                { new Guid("00000000-0000-0000-0000-000000001210"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Review reports and moderate content", "moderation.manage", null, null },
                { new Guid("00000000-0000-0000-0000-000000001211"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Manage membership plans, subscriptions and dues", "memberships.manage", null, null },
                { new Guid("00000000-0000-0000-0000-000000001212"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Record member payments", "payments.record", null, null }
            });

        migrationBuilder.InsertData(
            table: "Roles",
            columns: new[] { "Id", "CreatedAt", "CreatedBy", "Description", "Level", "Name", "UpdatedAt", "UpdatedBy", "WorkspaceId" },
            values: new object[,]
            {
                { new Guid("00000000-0000-0000-0000-000000000003"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Runs the gym day to day", 2, "Manager", null, null, null },
                { new Guid("00000000-0000-0000-0000-000000000004"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Trains members and manages own availability", 3, "Coach", null, null, null },
                { new Guid("00000000-0000-0000-0000-000000000005"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Checks members in and handles the counter", 3, "Front desk", null, null, null },
                { new Guid("00000000-0000-0000-0000-000000000006"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "A person who joined the gym", 4, "Member", null, null, null }
            });

        migrationBuilder.InsertData(
            table: "RolePermissions",
            columns: new[] { "PermissionId", "RoleId" },
            values: new object[,]
            {
                { new Guid("00000000-0000-0000-0000-000000001201"), new Guid("00000000-0000-0000-0000-000000000001") },
                { new Guid("00000000-0000-0000-0000-000000001202"), new Guid("00000000-0000-0000-0000-000000000001") },
                { new Guid("00000000-0000-0000-0000-000000001203"), new Guid("00000000-0000-0000-0000-000000000001") },
                { new Guid("00000000-0000-0000-0000-000000001204"), new Guid("00000000-0000-0000-0000-000000000001") },
                { new Guid("00000000-0000-0000-0000-000000001205"), new Guid("00000000-0000-0000-0000-000000000001") },
                { new Guid("00000000-0000-0000-0000-000000001206"), new Guid("00000000-0000-0000-0000-000000000001") },
                { new Guid("00000000-0000-0000-0000-000000001207"), new Guid("00000000-0000-0000-0000-000000000001") },
                { new Guid("00000000-0000-0000-0000-000000001208"), new Guid("00000000-0000-0000-0000-000000000001") },
                { new Guid("00000000-0000-0000-0000-000000001209"), new Guid("00000000-0000-0000-0000-000000000001") },
                { new Guid("00000000-0000-0000-0000-000000001210"), new Guid("00000000-0000-0000-0000-000000000001") },
                { new Guid("00000000-0000-0000-0000-000000001211"), new Guid("00000000-0000-0000-0000-000000000001") },
                { new Guid("00000000-0000-0000-0000-000000001212"), new Guid("00000000-0000-0000-0000-000000000001") },
                { new Guid("00000000-0000-0000-0000-000000000401"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000000501"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000000502"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000000503"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000000801"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000001102"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000001201"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000001202"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000001203"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000001204"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000001205"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000001206"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000001207"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000001208"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000001209"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000001210"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000001211"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000001212"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000001102"), new Guid("00000000-0000-0000-0000-000000000004") },
                { new Guid("00000000-0000-0000-0000-000000001209"), new Guid("00000000-0000-0000-0000-000000000004") },
                { new Guid("00000000-0000-0000-0000-000000001102"), new Guid("00000000-0000-0000-0000-000000000005") },
                { new Guid("00000000-0000-0000-0000-000000001201"), new Guid("00000000-0000-0000-0000-000000000005") },
                { new Guid("00000000-0000-0000-0000-000000001206"), new Guid("00000000-0000-0000-0000-000000000005") },
                { new Guid("00000000-0000-0000-0000-000000001208"), new Guid("00000000-0000-0000-0000-000000000005") },
                { new Guid("00000000-0000-0000-0000-000000001212"), new Guid("00000000-0000-0000-0000-000000000005") },
                { new Guid("00000000-0000-0000-0000-000000001102"), new Guid("00000000-0000-0000-0000-000000000006") }
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001201"), new Guid("00000000-0000-0000-0000-000000000001") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001202"), new Guid("00000000-0000-0000-0000-000000000001") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001203"), new Guid("00000000-0000-0000-0000-000000000001") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001204"), new Guid("00000000-0000-0000-0000-000000000001") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001205"), new Guid("00000000-0000-0000-0000-000000000001") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001206"), new Guid("00000000-0000-0000-0000-000000000001") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001207"), new Guid("00000000-0000-0000-0000-000000000001") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001208"), new Guid("00000000-0000-0000-0000-000000000001") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001209"), new Guid("00000000-0000-0000-0000-000000000001") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001210"), new Guid("00000000-0000-0000-0000-000000000001") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001211"), new Guid("00000000-0000-0000-0000-000000000001") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001212"), new Guid("00000000-0000-0000-0000-000000000001") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000000401"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000000501"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000000502"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000000503"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000000801"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001102"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001201"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001202"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001203"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001204"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001205"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001206"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001207"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001208"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001209"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001210"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001211"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001212"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001102"), new Guid("00000000-0000-0000-0000-000000000004") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001209"), new Guid("00000000-0000-0000-0000-000000000004") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001102"), new Guid("00000000-0000-0000-0000-000000000005") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001201"), new Guid("00000000-0000-0000-0000-000000000005") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001206"), new Guid("00000000-0000-0000-0000-000000000005") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001208"), new Guid("00000000-0000-0000-0000-000000000005") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001212"), new Guid("00000000-0000-0000-0000-000000000005") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001102"), new Guid("00000000-0000-0000-0000-000000000006") });

        migrationBuilder.DeleteData(
            table: "Permissions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001201"));

        migrationBuilder.DeleteData(
            table: "Permissions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001202"));

        migrationBuilder.DeleteData(
            table: "Permissions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001203"));

        migrationBuilder.DeleteData(
            table: "Permissions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001204"));

        migrationBuilder.DeleteData(
            table: "Permissions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001205"));

        migrationBuilder.DeleteData(
            table: "Permissions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001206"));

        migrationBuilder.DeleteData(
            table: "Permissions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001207"));

        migrationBuilder.DeleteData(
            table: "Permissions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001208"));

        migrationBuilder.DeleteData(
            table: "Permissions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001209"));

        migrationBuilder.DeleteData(
            table: "Permissions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001210"));

        migrationBuilder.DeleteData(
            table: "Permissions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001211"));

        migrationBuilder.DeleteData(
            table: "Permissions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001212"));

        migrationBuilder.DeleteData(
            table: "Roles",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000000003"));

        migrationBuilder.DeleteData(
            table: "Roles",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000000004"));

        migrationBuilder.DeleteData(
            table: "Roles",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000000005"));

        migrationBuilder.DeleteData(
            table: "Roles",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000000006"));
    }
}
