using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261209082930_RemoveRolesManageFromAdminAddDashboardAccess : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000000301"), new Guid("00000000-0000-0000-0000-000000000001") });

        migrationBuilder.InsertData(
            table: "Permissions",
            columns: new[] { "Id", "CreatedAt", "CreatedBy", "Description", "Name", "UpdatedAt", "UpdatedBy" },
            values: new object[] { new Guid("00000000-0000-0000-0000-000000001213"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Open the staff web dashboard (members use the mobile app)", "dashboard.access", null, null });

        migrationBuilder.InsertData(
            table: "RolePermissions",
            columns: new[] { "PermissionId", "RoleId" },
            values: new object[,]
            {
                { new Guid("00000000-0000-0000-0000-000000001213"), new Guid("00000000-0000-0000-0000-000000000001") },
                { new Guid("00000000-0000-0000-0000-000000001213"), new Guid("00000000-0000-0000-0000-000000000003") },
                { new Guid("00000000-0000-0000-0000-000000001213"), new Guid("00000000-0000-0000-0000-000000000004") },
                { new Guid("00000000-0000-0000-0000-000000001213"), new Guid("00000000-0000-0000-0000-000000000005") }
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001213"), new Guid("00000000-0000-0000-0000-000000000001") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001213"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001213"), new Guid("00000000-0000-0000-0000-000000000004") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001213"), new Guid("00000000-0000-0000-0000-000000000005") });

        migrationBuilder.DeleteData(
            table: "Permissions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001213"));

        migrationBuilder.InsertData(
            table: "RolePermissions",
            columns: new[] { "PermissionId", "RoleId" },
            values: new object[] { new Guid("00000000-0000-0000-0000-000000000301"), new Guid("00000000-0000-0000-0000-000000000001") });
    }
}
