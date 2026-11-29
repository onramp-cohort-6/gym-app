using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DropLegacyUserRoleAndTenantColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Roles_RoleId",
                table: "Users");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Tenants_TenantId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_RoleId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_TenantId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "RoleId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Users");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "Users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RoleId",
                table: "Users",
                type: "uuid",
                nullable: true);

            // Restore the legacy mirrors from memberships: prefer the user's LastWorkspaceId
            // when an active membership exists there, otherwise the oldest active membership.
            migrationBuilder.Sql("""
                UPDATE "Users" u
                SET "TenantId" = sel."WorkspaceId",
                    "RoleId"   = sel."RoleId"
                FROM (
                    SELECT DISTINCT ON (m."UserId") m."UserId", m."WorkspaceId", m."RoleId"
                    FROM "WorkspaceMemberships" m
                    JOIN "Users" u2 ON u2."Id" = m."UserId"
                    WHERE m."IsActive"
                    ORDER BY m."UserId",
                             CASE WHEN m."WorkspaceId" = u2."LastWorkspaceId" THEN 0 ELSE 1 END,
                             m."JoinedAt" ASC
                ) sel
                WHERE u."Id" = sel."UserId";
                """);

            // Anyone still role-less (no active membership at all) gets the seeded Admin role
            // so the column can go back to NOT NULL.
            migrationBuilder.Sql("""
                UPDATE "Users"
                SET "RoleId" = '00000000-0000-0000-0000-000000000001'
                WHERE "RoleId" IS NULL;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "RoleId",
                table: "Users",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_RoleId",
                table: "Users",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_TenantId",
                table: "Users",
                column: "TenantId");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Roles_RoleId",
                table: "Users",
                column: "RoleId",
                principalTable: "Roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Tenants_TenantId",
                table: "Users",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
