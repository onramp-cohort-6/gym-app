using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameTenantToWorkspace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RefreshTokens_Tenants_CurrentWorkspaceId",
                table: "RefreshTokens");

            migrationBuilder.DropForeignKey(
                name: "FK_Roles_Tenants_TenantId",
                table: "Roles");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Tenants_LastWorkspaceId",
                table: "Users");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkspaceInvites_Tenants_WorkspaceId",
                table: "WorkspaceInvites");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkspaceMemberships_Tenants_WorkspaceId",
                table: "WorkspaceMemberships");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Tenants",
                table: "Tenants");

            migrationBuilder.RenameTable(
                name: "Tenants",
                newName: "Workspaces");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "Tickets",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_Tickets_TenantId_CreatedByUserId",
                table: "Tickets",
                newName: "IX_Tickets_WorkspaceId_CreatedByUserId");

            migrationBuilder.RenameIndex(
                name: "IX_Tickets_TenantId_AssigneeUserId",
                table: "Tickets",
                newName: "IX_Tickets_WorkspaceId_AssigneeUserId");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "Roles",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_Roles_TenantId",
                table: "Roles",
                newName: "IX_Roles_WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_Roles_Name_TenantId",
                table: "Roles",
                newName: "IX_Roles_Name_WorkspaceId");

            migrationBuilder.RenameColumn(
                name: "TenantId",
                table: "activity_logs",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_activity_logs_TenantId_CreatedAt",
                table: "activity_logs",
                newName: "IX_activity_logs_WorkspaceId_CreatedAt");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Workspaces",
                table: "Workspaces",
                column: "Id");

            migrationBuilder.Sql(
                "UPDATE \"activity_logs\" SET \"EntityType\" = 'Workspace' WHERE \"EntityType\" = 'Tenant';");

            migrationBuilder.AddForeignKey(
                name: "FK_RefreshTokens_Workspaces_CurrentWorkspaceId",
                table: "RefreshTokens",
                column: "CurrentWorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Roles_Workspaces_WorkspaceId",
                table: "Roles",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Workspaces_LastWorkspaceId",
                table: "Users",
                column: "LastWorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkspaceInvites_Workspaces_WorkspaceId",
                table: "WorkspaceInvites",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkspaceMemberships_Workspaces_WorkspaceId",
                table: "WorkspaceMemberships",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RefreshTokens_Workspaces_CurrentWorkspaceId",
                table: "RefreshTokens");

            migrationBuilder.DropForeignKey(
                name: "FK_Roles_Workspaces_WorkspaceId",
                table: "Roles");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Workspaces_LastWorkspaceId",
                table: "Users");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkspaceInvites_Workspaces_WorkspaceId",
                table: "WorkspaceInvites");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkspaceMemberships_Workspaces_WorkspaceId",
                table: "WorkspaceMemberships");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Workspaces",
                table: "Workspaces");

            migrationBuilder.RenameTable(
                name: "Workspaces",
                newName: "Tenants");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "Tickets",
                newName: "TenantId");

            migrationBuilder.RenameIndex(
                name: "IX_Tickets_WorkspaceId_CreatedByUserId",
                table: "Tickets",
                newName: "IX_Tickets_TenantId_CreatedByUserId");

            migrationBuilder.RenameIndex(
                name: "IX_Tickets_WorkspaceId_AssigneeUserId",
                table: "Tickets",
                newName: "IX_Tickets_TenantId_AssigneeUserId");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "Roles",
                newName: "TenantId");

            migrationBuilder.RenameIndex(
                name: "IX_Roles_WorkspaceId",
                table: "Roles",
                newName: "IX_Roles_TenantId");

            migrationBuilder.RenameIndex(
                name: "IX_Roles_Name_WorkspaceId",
                table: "Roles",
                newName: "IX_Roles_Name_TenantId");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "activity_logs",
                newName: "TenantId");

            migrationBuilder.RenameIndex(
                name: "IX_activity_logs_WorkspaceId_CreatedAt",
                table: "activity_logs",
                newName: "IX_activity_logs_TenantId_CreatedAt");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Tenants",
                table: "Tenants",
                column: "Id");

            migrationBuilder.Sql(
                "UPDATE \"activity_logs\" SET \"EntityType\" = 'Tenant' WHERE \"EntityType\" = 'Workspace';");

            migrationBuilder.AddForeignKey(
                name: "FK_RefreshTokens_Tenants_CurrentWorkspaceId",
                table: "RefreshTokens",
                column: "CurrentWorkspaceId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Roles_Tenants_TenantId",
                table: "Roles",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Tenants_LastWorkspaceId",
                table: "Users",
                column: "LastWorkspaceId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkspaceInvites_Tenants_WorkspaceId",
                table: "WorkspaceInvites",
                column: "WorkspaceId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkspaceMemberships_Tenants_WorkspaceId",
                table: "WorkspaceMemberships",
                column: "WorkspaceId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
