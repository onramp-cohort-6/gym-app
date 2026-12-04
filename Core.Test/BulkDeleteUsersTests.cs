using Core.Application.Common;
using Core.Application.Features.Users.Commands.BulkDeleteUsers;
using Core.Application.Features.Users.Commands.UpdateUser;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// <c>BulkDeleteUsersCommand</c> (<c>POST /users/bulk-delete</c>): the single delete's rules applied to up to 100 ids in
/// one request, with one result per id, and activity-logged like the single delete. Also covers the batched workspace
/// read that the deactivation cascade of <c>UpdateUserCommand</c> now uses.
/// </summary>
[Collection("Integration")]
public sealed class BulkDeleteUsersTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>A platform admin deletes several users at once: each is soft-deleted and deactivated and each gets an activity row.</summary>
    [Fact]
    public async Task Platform_admin_deletes_many_users_in_one_request()
    {
        var caller = await SeedUserAsync(platformAdmin: true);
        var targets = new[] { await SeedUserAsync(), await SeedUserAsync(), await SeedUserAsync() };
        var ids = targets.Select(t => t.Id).ToList();

        await using var ctx = As(caller.Id, caller.Email!);
        var result = await ctx.Sender.Send(new BulkDeleteUsersCommand(ids));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(3, result.Value!.Requested);
        Assert.Equal(3, result.Value.Deleted);
        Assert.Equal(0, result.Value.Failed);
        Assert.All(result.Value.Results, r => Assert.True(r.Success));

        await using var db = SeedDb();
        var rows = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToListAsync();
        Assert.All(rows, u =>
        {
            Assert.True(u.IsDeleted);
            Assert.False(u.IsActive);
        });
        var logged = await db.ActivityLogs.AsNoTracking()
            .Where(a => a.EntityType == "User" && a.Action == "Deleted" && ids.Contains(a.EntityId) && a.UserId == caller.Id)
            .CountAsync();
        Assert.Equal(3, logged);
    }

    /// <summary>Each id has its own outcome: an unknown id, an already deleted user, yourself and a duplicate never block the valid ones.</summary>
    [Fact]
    public async Task Each_id_gets_its_own_result_and_a_refusal_does_not_block_the_others()
    {
        var caller = await SeedUserAsync(platformAdmin: true);
        var good = await SeedUserAsync();
        var alreadyDeleted = await SeedUserAsync(deleted: true);
        var unknown = Guid.NewGuid();

        await using var ctx = As(caller.Id, caller.Email!);
        var result = await ctx.Sender.Send(new BulkDeleteUsersCommand([good.Id, unknown, caller.Id, alreadyDeleted.Id, good.Id]));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(4, result.Value!.Requested); // the duplicate collapsed
        Assert.Equal(1, result.Value.Deleted);
        Assert.Equal(3, result.Value.Failed);
        Assert.Equal([good.Id, unknown, caller.Id, alreadyDeleted.Id], result.Value.Results.Select(r => r.UserId));

        Assert.True(result.Value.Results.Single(r => r.UserId == good.Id).Success);
        Assert.Equal("Users.NotFound", result.Value.Results.Single(r => r.UserId == unknown).ErrorCode);
        Assert.Equal("Users.CannotDeleteSelf", result.Value.Results.Single(r => r.UserId == caller.Id).ErrorCode);
        Assert.Equal("Users.NotFound", result.Value.Results.Single(r => r.UserId == alreadyDeleted.Id).ErrorCode);

        await using var db = SeedDb();
        Assert.False((await db.Users.AsNoTracking().SingleAsync(u => u.Id == caller.Id)).IsDeleted);
        Assert.True((await db.Users.AsNoTracking().SingleAsync(u => u.Id == good.Id)).IsDeleted);
    }

    /// <summary>A caller who is not a platform admin gets the single delete's refusal for every id and nothing is deleted.</summary>
    [Fact]
    public async Task A_non_platform_admin_is_refused_per_id_and_nothing_is_deleted()
    {
        var workspaceAdmin = await SeedUserAsync(workspaceAdmin: true);
        var ordinary = await SeedUserAsync();
        var platformAdmin = await SeedUserAsync(platformAdmin: true);

        await using var ctx = As(workspaceAdmin.Id, workspaceAdmin.Email!);
        var result = await ctx.Sender.Send(new BulkDeleteUsersCommand([ordinary.Id, platformAdmin.Id]));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(0, result.Value!.Deleted);
        Assert.Equal("Users.PlatformAdminOnly", result.Value.Results.Single(r => r.UserId == ordinary.Id).ErrorCode);
        Assert.Equal("Users.TargetIsPlatformAdmin", result.Value.Results.Single(r => r.UserId == platformAdmin.Id).ErrorCode);

        await using var db = SeedDb();
        Assert.All(await db.Users.AsNoTracking().Where(u => u.Id == ordinary.Id || u.Id == platformAdmin.Id).ToListAsync(), u => Assert.False(u.IsDeleted));
    }

    /// <summary>A platform admin can delete another platform admin while at least one active platform admin (the caller) remains; the guard is the single delete's.</summary>
    [Fact]
    public async Task A_platform_admin_can_delete_another_platform_admin_while_one_remains()
    {
        var caller = await SeedUserAsync(platformAdmin: true);
        var other = await SeedUserAsync(platformAdmin: true);

        // Only the caller and one other platform admin are active.
        await using (var db = SeedDb())
        {
            await db.Users
                .Where(u => u.IsPlatformAdmin && u.Id != caller.Id && u.Id != other.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, false));
        }

        await using var ctx = As(caller.Id, caller.Email!);
        var result = await ctx.Sender.Send(new BulkDeleteUsersCommand([other.Id]));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(1, result.Value!.Deleted);

        await using var verify = SeedDb();
        Assert.True((await verify.Users.AsNoTracking().SingleAsync(u => u.Id == other.Id)).IsDeleted);
        Assert.False((await verify.Users.AsNoTracking().SingleAsync(u => u.Id == caller.Id)).IsDeleted);
    }

    /// <summary>An empty list, a list over 100 ids and an empty id are rejected before anything runs.</summary>
    [Fact]
    public async Task Invalid_requests_are_rejected_by_validation()
    {
        var caller = await SeedUserAsync(platformAdmin: true);
        await using var ctx = As(caller.Id, caller.Email!);

        var empty = await ctx.Sender.Send(new BulkDeleteUsersCommand([]));
        var tooMany = await ctx.Sender.Send(new BulkDeleteUsersCommand(Enumerable.Range(0, 101).Select(_ => Guid.NewGuid()).ToList()));
        var emptyId = await ctx.Sender.Send(new BulkDeleteUsersCommand([Guid.Empty]));

        Assert.All(new[] { empty, tooMany, emptyId }, r =>
        {
            Assert.False(r.IsSuccess);
            Assert.Equal(ErrorType.Validation, r.Error!.Type);
        });
    }

    /// <summary>Exactly 100 ids is accepted (the limit is inclusive).</summary>
    [Fact]
    public async Task A_hundred_ids_is_accepted()
    {
        var caller = await SeedUserAsync(platformAdmin: true);
        await using var ctx = As(caller.Id, caller.Email!);

        var result = await ctx.Sender.Send(new BulkDeleteUsersCommand(Enumerable.Range(0, 100).Select(_ => Guid.NewGuid()).ToList()));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(100, result.Value!.Requested);
        Assert.Equal(100, result.Value.Failed);
    }

    /// <summary>An anonymous caller gets the unauthorized error, not a result list.</summary>
    [Fact]
    public async Task Anonymous_callers_are_refused()
    {
        await using var ctx = AsAnon();

        var result = await ctx.Sender.Send(new BulkDeleteUsersCommand([Guid.NewGuid()]));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error!.Code);
    }

    // ── Deactivation cascade (batched workspace read) ─────────────────────────

    /// <summary>Deactivating a user who administers several workspaces deactivates all of them in one go, and reactivating restores them.</summary>
    [Fact]
    public async Task Deactivation_cascades_to_every_administered_workspace_and_reactivation_restores_them()
    {
        var caller = await SeedUserAsync(platformAdmin: true);
        var target = await SeedUserAsync();
        var workspaceIds = new List<Guid>();
        await using (var db = SeedDb())
        {
            for (var i = 0; i < 3; i++)
            {
                var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"Cascade-{Uid()}" };
                workspaceIds.Add(workspace.Id);
                db.Workspaces.Add(workspace);
                db.WorkspaceMemberships.Add(new WorkspaceMembership
                {
                    Id = Guid.NewGuid(), UserId = target.Id, WorkspaceId = workspace.Id, RoleId = AdminRoleId,
                    IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
                });
            }

            await db.SaveChangesAsync();
        }

        await using var ctx = As(caller.Id, caller.Email!);
        var deactivate = await ctx.Sender.Send(Update(target.Id, isActive: false));
        Assert.True(deactivate.IsSuccess, deactivate.Error?.Message);

        await using (var db = SeedDb())
            Assert.All(await db.Workspaces.AsNoTracking().Where(w => workspaceIds.Contains(w.Id)).ToListAsync(), w => Assert.False(w.IsActive));

        var reactivate = await ctx.Sender.Send(Update(target.Id, isActive: true));
        Assert.True(reactivate.IsSuccess, reactivate.Error?.Message);

        await using (var db = SeedDb())
            Assert.All(await db.Workspaces.AsNoTracking().Where(w => workspaceIds.Contains(w.Id)).ToListAsync(), w => Assert.True(w.IsActive));
    }

    // ── Seed helpers ──────────────────────────────────────────────────────────

    private static UpdateUserCommand Update(Guid userId, bool isActive) =>
        new(userId, null, null, null, null, null, isActive, null, null, null, null, null);

    private async Task<User> SeedUserAsync(bool platformAdmin = false, bool workspaceAdmin = false, bool deleted = false)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId, Email = $"bulk-{Uid()}@test.local", FirstName = "Bulk", PasswordHash = "x",
            IsPlatformAdmin = platformAdmin, IsActive = !deleted, IsDeleted = deleted, EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId }, Notifications = new NotificationSettings { UserId = userId },
        };

        await using var db = SeedDb();
        db.Users.Add(user);
        if (workspaceAdmin)
        {
            var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
            db.Workspaces.Add(workspace);
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspace.Id, RoleId = AdminRoleId,
                IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
        }

        await db.SaveChangesAsync();
        return user;
    }
}
