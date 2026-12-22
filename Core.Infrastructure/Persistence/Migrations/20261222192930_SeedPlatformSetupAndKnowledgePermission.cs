using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261222192930_SeedPlatformSetupAndKnowledgePermission : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.UpdateData(
            table: "AppSettings",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-0000000000a0"),
            column: "SetupCompleted",
            value: true);

        migrationBuilder.InsertData(
            table: "Permissions",
            columns: new[] { "Id", "CreatedAt", "CreatedBy", "Description", "Name", "UpdatedAt", "UpdatedBy" },
            values: new object[] { new Guid("00000000-0000-0000-0000-000000001214"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Manage the knowledge base and answer assistant escalations", "knowledge.manage", null, null });

        migrationBuilder.InsertData(
            table: "RolePermissions",
            columns: new[] { "PermissionId", "RoleId" },
            values: new object[,]
            {
                { new Guid("00000000-0000-0000-0000-000000001214"), new Guid("00000000-0000-0000-0000-000000000001") },
                { new Guid("00000000-0000-0000-0000-000000001214"), new Guid("00000000-0000-0000-0000-000000000003") }
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001214"), new Guid("00000000-0000-0000-0000-000000000001") });

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001214"), new Guid("00000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "Permissions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001214"));

        migrationBuilder.UpdateData(
            table: "AppSettings",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-0000000000a0"),
            column: "SetupCompleted",
            value: false);
    }
}
