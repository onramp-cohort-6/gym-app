using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BackfillOrphanMemberships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // A4 orphan backfill — every user must hold at least one active membership.
            // For each user with NO WorkspaceMembership row at all: create a fresh
            // "Personal" workspace, seat them in it with the seeded global Admin role
            // (00000000-0000-0000-0000-000000000001), and point LastWorkspaceId at it.
            // Idempotent: re-running finds zero rows matching the NOT EXISTS guard.
            // md5(random()::text)::uuid trick — no pgcrypto extension needed (same shape
            // as 20260905161816_AddWorkspaceMembershipsAndBackfill).
            migrationBuilder.Sql(
                """
                DO $$
                DECLARE
                    r RECORD;
                    new_workspace_id uuid;
                BEGIN
                    FOR r IN
                        SELECT u."Id"
                        FROM "Users" u
                        WHERE NOT EXISTS (
                            SELECT 1 FROM "WorkspaceMemberships" wm
                            WHERE wm."UserId" = u."Id"
                        )
                    LOOP
                        new_workspace_id := (md5(random()::text || clock_timestamp()::text || r."Id"::text))::uuid;

                        INSERT INTO "Tenants" ("Id", "Name", "ParentTenantId", "IsActive", "CreatedAt", "CreatedBy", "UpdatedAt", "UpdatedBy")
                        VALUES (new_workspace_id, 'Personal', NULL, true, now(), 'System.OrphanBackfill', NULL, NULL);

                        INSERT INTO "WorkspaceMemberships" ("Id", "UserId", "WorkspaceId", "RoleId", "IsActive", "JoinedAt", "CreatedAt", "CreatedBy", "UpdatedAt", "UpdatedBy")
                        VALUES ((md5(random()::text || clock_timestamp()::text || r."Id"::text || 'm'))::uuid,
                                r."Id", new_workspace_id, '00000000-0000-0000-0000-000000000001', true, now(), now(), 'System.OrphanBackfill', NULL, NULL);

                        UPDATE "Users" SET "LastWorkspaceId" = new_workspace_id WHERE "Id" = r."Id";
                    END LOOP;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally no-op: the backfill only creates workspaces/memberships for
            // previously-orphaned accounts — rolling it back would strand them again.
        }
    }
}
