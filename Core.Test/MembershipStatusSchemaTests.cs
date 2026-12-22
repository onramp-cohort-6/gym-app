using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Infrastructure.Persistence.Repositories;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M1.0-B schema (ER v4.2): membership status and approval columns, the partial unique membership rule,
/// <c>GymSettings.JoinRequiresApproval</c> and the member invite code, on the real database.
/// </summary>
[Collection("Integration")]
public sealed class MembershipStatusSchemaTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private CoreDbContext Db(TenantScope scope)
        => new(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);

    private static TenantScope NewScope() => new(NullLogger<TenantScope>.Instance);

    private WorkspaceMembership Membership(Guid userId, Guid workspaceId, MembershipStatus status, DateTimeOffset? joinedAt = null) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        WorkspaceId = workspaceId,
        RoleId = UserRoleId,
        Status = status,
        IsActive = status == MembershipStatus.Active,
        JoinedAt = joinedAt ?? DateTimeOffset.UtcNow,
    };

    private async Task<(Workspace Gym, User User)> SeedGymAndUserAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"s-{Uid()}" };
        var user = new User { Id = Guid.NewGuid(), Email = $"s-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        await using var seed = SeedDb();
        seed.Workspaces.Add(gym);
        seed.Users.Add(user);
        await seed.SaveChangesAsync();
        return (gym, user);
    }

    /// <summary>A new membership is Active with no approval or referral, and a new gym requires approval to join.</summary>
    [Fact]
    public async Task Defaults_are_applied()
    {
        var (gym, user) = await SeedGymAndUserAsync();
        var membership = new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = gym.Id, RoleId = UserRoleId,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        };
        await using (var seed = SeedDb())
        {
            seed.WorkspaceMemberships.Add(membership);
            await seed.SaveChangesAsync();
        }

        var scope = NewScope();
        scope.UseWorkspace(gym.Id);
        await using (var db = Db(scope))
        {
            db.GymSettings.Add(new GymSettings
            {
                WorkspaceId = gym.Id,
                JoinCode = "JC" + Uid().ToUpperInvariant(),
                CheckInQrToken = Guid.NewGuid().ToString("N"),
            });
            await db.SaveChangesAsync();
        }

        await using var read = Db(scope);
        var row = await read.WorkspaceMemberships.SingleAsync(m => m.Id == membership.Id);
        Assert.Equal(MembershipStatus.Active, row.Status);
        Assert.Null(row.ApprovedByUserId);
        Assert.Null(row.ApprovedAt);
        Assert.Null(row.ReferredByUserId);
        Assert.True((await read.GymSettings.SingleAsync()).JoinRequiresApproval);
    }

    /// <summary>A user cannot hold two Pending or Active memberships in one gym.</summary>
    [Fact]
    public async Task Second_pending_or_active_membership_in_one_gym_is_refused()
    {
        var (gym, user) = await SeedGymAndUserAsync();
        await using (var seed = SeedDb())
        {
            seed.WorkspaceMemberships.Add(Membership(user.Id, gym.Id, MembershipStatus.Active));
            await seed.SaveChangesAsync();
        }

        await using var again = SeedDb();
        again.WorkspaceMemberships.Add(Membership(user.Id, gym.Id, MembershipStatus.Pending));
        await Assert.ThrowsAsync<DbUpdateException>(() => again.SaveChangesAsync());
    }

    /// <summary>A Rejected or Left membership stays as history, and the same user may join the same gym again.</summary>
    [Fact]
    public async Task Rejected_or_left_user_may_join_again()
    {
        var (gym, user) = await SeedGymAndUserAsync();
        await using (var seed = SeedDb())
        {
            seed.WorkspaceMemberships.AddRange(
                Membership(user.Id, gym.Id, MembershipStatus.Rejected),
                Membership(user.Id, gym.Id, MembershipStatus.Left),
                Membership(user.Id, gym.Id, MembershipStatus.Pending));
            await seed.SaveChangesAsync();
        }

        await using var read = SeedDb();
        Assert.Equal(3, await read.WorkspaceMemberships.CountAsync(m => m.UserId == user.Id && m.WorkspaceId == gym.Id));
    }

    /// <summary>The membership lookup returns the current (Active, then Pending) row, not an older Left one.</summary>
    [Fact]
    public async Task Membership_lookup_prefers_the_current_row_over_history()
    {
        var (gym, user) = await SeedGymAndUserAsync();
        var current = Membership(user.Id, gym.Id, MembershipStatus.Active, DateTimeOffset.UtcNow.AddDays(-30));
        await using (var seed = SeedDb())
        {
            seed.WorkspaceMemberships.AddRange(
                current,
                Membership(user.Id, gym.Id, MembershipStatus.Left, DateTimeOffset.UtcNow.AddDays(-1)));
            await seed.SaveChangesAsync();
        }

        await using var db = SeedDb();
        var repository = new WorkspaceMembershipRepository(db, NullLogger<WorkspaceMembershipRepository>.Instance);

        var found = await repository.GetAsync(user.Id, gym.Id);

        Assert.Equal(current.Id, found?.Id);
    }

    /// <summary>A personal invite code is unique across all gyms, so a join can resolve it without a gym.</summary>
    [Fact]
    public async Task Invite_code_is_unique_across_gyms()
    {
        var (gymA, userA) = await SeedGymAndUserAsync();
        var (gymB, userB) = await SeedGymAndUserAsync();
        var membershipA = Membership(userA.Id, gymA.Id, MembershipStatus.Active);
        var membershipB = Membership(userB.Id, gymB.Id, MembershipStatus.Active);
        await using (var seed = SeedDb())
        {
            seed.WorkspaceMemberships.AddRange(membershipA, membershipB);
            await seed.SaveChangesAsync();
        }

        var code = Uid() + "XY";
        var setup = NewScope();
        using (setup.Bypass("test seed of two gyms"))
        {
            await using (var db = Db(setup))
            {
                db.MemberProfiles.Add(new MemberProfile { WorkspaceMembershipId = membershipA.Id, WorkspaceId = gymA.Id, InviteCode = code });
                await db.SaveChangesAsync();
            }

            await using var clash = Db(setup);
            clash.MemberProfiles.Add(new MemberProfile { WorkspaceMembershipId = membershipB.Id, WorkspaceId = gymB.Id, InviteCode = code });
            await Assert.ThrowsAsync<DbUpdateException>(() => clash.SaveChangesAsync());
        }
    }
}
