using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkspaceMembershipsAndBackfill : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkspaceMemberships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    JoinedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    InvitedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkspaceMemberships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkspaceMemberships_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkspaceMemberships_Tenants_WorkspaceId",
                        column: x => x.WorkspaceId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_WorkspaceMemberships_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceMemberships_RoleId",
                table: "WorkspaceMemberships",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceMemberships_UserId_WorkspaceId",
                table: "WorkspaceMemberships",
                columns: new[] { "UserId", "WorkspaceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkspaceMemberships_WorkspaceId",
                table: "WorkspaceMemberships",
                column: "WorkspaceId");

            // --- Data backfill (Plan.md Phase 19 exit criteria: no user with zero workspaces,
            // no behavior change for a single-workspace user) ---
            //
            // 1. Every user who registered before this migration has TenantId = null (the old
            //    RegisterCommandHandler always left it null). Give each of them their own
            //    "Personal" workspace and point TenantId at it — same shape a brand-new
            //    registration produces now. Uses the md5(random())::uuid trick instead of
            //    gen_random_uuid()/pgcrypto so this doesn't need a DB extension enabled.
            migrationBuilder.Sql(
                """
                DO $$
                DECLARE
                    r RECORD;
                    new_workspace_id uuid;
                BEGIN
                    FOR r IN SELECT "Id" FROM "Users" WHERE "TenantId" IS NULL LOOP
                        new_workspace_id := (md5(random()::text || clock_timestamp()::text))::uuid;

                        INSERT INTO "Tenants" ("Id", "Name", "ParentTenantId", "CreatedAt", "CreatedBy", "UpdatedAt", "UpdatedBy")
                        VALUES (new_workspace_id, 'Personal', NULL, now(), 'System.Phase19Backfill', NULL, NULL);

                        UPDATE "Users" SET "TenantId" = new_workspace_id WHERE "Id" = r."Id";
                    END LOOP;
                END $$;
                """);

            // 2. Every user now has a non-null TenantId (pre-existing or just backfilled above).
            //    Create the WorkspaceMembership row that mirrors it — their existing RoleId,
            //    active, joined "now" (the real join date isn't tracked pre-Phase-19).
            migrationBuilder.Sql(
                """
                INSERT INTO "WorkspaceMemberships" ("Id", "UserId", "WorkspaceId", "RoleId", "IsActive", "JoinedAt", "CreatedAt", "CreatedBy", "UpdatedAt", "UpdatedBy")
                SELECT (md5(random()::text || clock_timestamp()::text || u."Id"::text))::uuid,
                       u."Id", u."TenantId", u."RoleId", true, now(), now(), 'System.Phase19Backfill', NULL, NULL
                FROM "Users" u
                WHERE NOT EXISTS (
                    SELECT 1 FROM "WorkspaceMemberships" wm
                    WHERE wm."UserId" = u."Id" AND wm."WorkspaceId" = u."TenantId"
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkspaceMemberships");

            // Deliberately not reverting the "Personal" Tenant rows created by the backfill above —
            // Down() undoes schema, not a full data-history rewind; those rows are harmless leftover
            // Tenants (same as any other) if this migration is ever rolled back.
        }
    }
}
