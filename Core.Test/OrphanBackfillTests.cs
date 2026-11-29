using Microsoft.EntityFrameworkCore;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration proof for the A4 invariant: after the orphan-backfill migration,
/// every user holds at least one active WorkspaceMembership.
///
/// The test seeds a deliberately orphaned user (no membership rows — the exact state
/// the migration repairs), executes the migration's DO block verbatim against the
/// test database, and asserts the account ends up seated in a new "Personal"
/// workspace with the seeded Admin role and LastWorkspaceId pointing at it.
/// </summary>
[Collection("Integration")]
public sealed class OrphanBackfillTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>The SQL body of migration 20261101112800_BackfillOrphanMemberships, minus the
    /// parent-workspace column that Stage B's RemoveWorkspaceHierarchy migration dropped.</summary>
    private const string BackfillSql = """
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

                INSERT INTO "Workspaces" ("Id", "Name", "IsActive", "CreatedAt", "CreatedBy", "UpdatedAt", "UpdatedBy")
                VALUES (new_workspace_id, 'Personal', true, now(), 'System.OrphanBackfill', NULL, NULL);

                INSERT INTO "WorkspaceMemberships" ("Id", "UserId", "WorkspaceId", "RoleId", "IsActive", "JoinedAt", "CreatedAt", "CreatedBy", "UpdatedAt", "UpdatedBy")
                VALUES ((md5(random()::text || clock_timestamp()::text || r."Id"::text || 'm'))::uuid,
                        r."Id", new_workspace_id, '00000000-0000-0000-0000-000000000001', true, now(), now(), 'System.OrphanBackfill', NULL, NULL);

                UPDATE "Users" SET "LastWorkspaceId" = new_workspace_id WHERE "Id" = r."Id";
            END LOOP;
        END $$;
        """;

    [Fact]
    public async Task Backfill_seats_orphaned_users_in_personal_workspace()
    {
        // Seed an orphan: no WorkspaceMembership row at all
        var orphanId = Guid.NewGuid();
        var orphan = new User
        {
            Id = orphanId, Email = $"orphan-{Uid()}@test.local", FirstName = "Orphan",
            PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = orphanId },
            Notifications = new NotificationSettings { UserId = orphanId },
        };

        await using var db = SeedDb();
        db.Users.Add(orphan);
        await db.SaveChangesAsync();

        // Sanity: the orphan is indeed unseated
        Assert.False(await db.WorkspaceMemberships.AnyAsync(m => m.UserId == orphanId));

        // Run the migration's backfill block
        await db.Database.ExecuteSqlRawAsync(BackfillSql);

        await using var verify = SeedDb();

        // A Personal workspace was created for this user
        var membership = await verify.WorkspaceMemberships
            .Include(m => m.Role)
            .FirstOrDefaultAsync(m => m.UserId == orphanId);
        Assert.NotNull(membership);
        Assert.True(membership.IsActive);
        Assert.Equal(AdminRoleId, membership.RoleId);
        Assert.Equal(1, membership.Role.Level);

        var workspace = await verify.Workspaces.FindAsync(membership.WorkspaceId);
        Assert.NotNull(workspace);
        Assert.Equal("Personal", workspace!.Name);
        Assert.True(workspace.IsActive);

        var user = await verify.Users.FindAsync(orphanId);
        Assert.Equal(membership.WorkspaceId, user!.LastWorkspaceId);
    }

    [Fact]
    public async Task Backfill_is_idempotent_and_leaves_membered_users_untouched()
    {
        // A user who already holds a membership anywhere must NOT be backfilled
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var memberedId = Guid.NewGuid();
        var membered = new User
        {
            Id = memberedId, Email = $"ok-{Uid()}@test.local", FirstName = "Ok",
            PasswordHash = "x", LastWorkspaceId = workspace.Id, IsActive = true,
            Mfa = new MfaSettings { UserId = memberedId },
            Notifications = new NotificationSettings { UserId = memberedId },
        };

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(membered);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = memberedId, WorkspaceId = workspace.Id,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        var before = await db.WorkspaceMemberships.CountAsync(m => m.UserId == memberedId);

        // Running the backfill twice must not create extra memberships or workspaces
        await db.Database.ExecuteSqlRawAsync(BackfillSql);
        await db.Database.ExecuteSqlRawAsync(BackfillSql);

        await using var verify = SeedDb();
        var after = await verify.WorkspaceMemberships.CountAsync(m => m.UserId == memberedId);
        Assert.Equal(before, after);

        // The pre-existing membered user kept its original workspace seat
        var membership = await verify.WorkspaceMemberships.FirstAsync(m => m.UserId == memberedId);
        Assert.Equal(workspace.Id, membership.WorkspaceId);
    }
}
