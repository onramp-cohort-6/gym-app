using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetGymMember;
using Core.Application.Features.Gyms.Queries.GetGymMembers;
using Core.Domain.CheckIns;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>The staff members list and member page (<c>GET /gyms/mine/members</c> and <c>/{userId}</c>).</summary>
[Collection("Integration")]
public sealed class GymMembersListTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private sealed record Seeded(Workspace Gym, User Staff, User Layla, User Omar, User Sara, User Pending);

    private async Task<User> AddMemberAsync(
        Workspace gym, string first, string last, Guid roleId, MembershipStatus status = MembershipStatus.Active, string? number = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = $"u-{Uid()}@test.local",
            FirstName = first,
            LastName = last,
            PasswordHash = "x",
            IsActive = true,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        };
        var membership = new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = id,
            WorkspaceId = gym.Id,
            RoleId = roleId,
            Status = status,
            IsActive = status == MembershipStatus.Active,
            JoinedAt = DateTimeOffset.UtcNow.AddDays(-30),
        };
        await using (var seed = SeedDb())
        {
            seed.Users.Add(user);
            seed.WorkspaceMemberships.Add(membership);
            await seed.SaveChangesAsync();
        }

        if (number is not null)
            await InTenantAsync(gym.Id, db => db.MemberProfiles.Add(new MemberProfile
            {
                WorkspaceMembershipId = membership.Id,
                WorkspaceId = gym.Id,
                MemberNumber = number,
            }));
        return user;
    }

    private async Task InTenantAsync(Guid gymId, Action<CoreDbContext> change)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        scope.UseWorkspace(gymId);
        await using var db = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);
        change(db);
        await db.SaveChangesAsync();
    }

    private async Task<Seeded> SeedAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = "Asia/Riyadh", Kind = WorkspaceKind.Managed };
        await using (var seed = SeedDb())
        {
            seed.Workspaces.Add(gym);
            await seed.SaveChangesAsync();
        }

        var staff = await AddMemberAsync(gym, "Sam", "Staff", AdminRoleId);
        var layla = await AddMemberAsync(gym, "Layla", "Abboud", GymRoles.MemberId, number: "M-0001");
        var omar = await AddMemberAsync(gym, "Omar", "Khoury", GymRoles.MemberId, number: "M-0002");
        var sara = await AddMemberAsync(gym, "Sara", "Nasr", GymRoles.MemberId);
        var pending = await AddMemberAsync(gym, "Pat", "Pending", GymRoles.MemberId, MembershipStatus.Pending);

        var now = DateTimeOffset.UtcNow;
        await InTenantAsync(gym.Id, db =>
        {
            db.MemberPoints.Add(new MemberPoints { WorkspaceId = gym.Id, UserId = layla.Id, Balance = 120, LifetimePoints = 700, LevelNumber = 2 });
            db.CheckIns.Add(new CheckIn { Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = layla.Id, CheckedInAt = now.AddDays(-5), LocalDate = DateOnly.FromDateTime(now.UtcDateTime.AddDays(-5)), Status = CheckInStatus.Accepted });
            db.CheckIns.Add(new CheckIn { Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = layla.Id, CheckedInAt = now.AddDays(-1), LocalDate = DateOnly.FromDateTime(now.UtcDateTime.AddDays(-1)), Status = CheckInStatus.Accepted });
            // A refused attempt is not a visit.
            db.CheckIns.Add(new CheckIn { Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = layla.Id, CheckedInAt = now, LocalDate = DateOnly.FromDateTime(now.UtcDateTime), Status = CheckInStatus.Refused, RefusalReason = CheckInRefusalReason.TooFar });
        });
        return new Seeded(gym, staff, layla, omar, sara, pending);
    }

    /// <summary>The list shows active members only by default, with points and the last accepted visit, and no member of another gym.</summary>
    [Fact]
    public async Task List_defaults_to_active_members_with_points_and_last_visit()
    {
        var s = await SeedAsync();
        var other = await SeedAsync(); // another gym's members must never show up

        await using var ctx = As(s.Staff.Id, s.Staff.Email!, workspaceId: s.Gym.Id);
        var result = await ctx.Sender.Send(new GetGymMembersQuery(1, 50, null, null, null));

        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code + ": " + result.Error.Message);
        var rows = result.Value!.Items;
        Assert.Equal(4, rows.Count); // staff, Layla, Omar, Sara; not the pending one
        Assert.DoesNotContain(rows, r => r.UserId == s.Pending.Id || r.UserId == other.Layla.Id);

        var layla = rows.Single(r => r.UserId == s.Layla.Id);
        Assert.Equal("Layla Abboud", layla.DisplayName);
        Assert.Equal(120, layla.Points);
        Assert.NotNull(layla.LastVisitAt);
        Assert.InRange(layla.LastVisitAt!.Value, DateTimeOffset.UtcNow.AddDays(-1.1), DateTimeOffset.UtcNow.AddHours(-23)); // the refused attempt today is ignored

        var sara = rows.Single(r => r.UserId == s.Sara.Id);
        Assert.Equal(0, sara.Points);
        Assert.Null(sara.LastVisitAt);
    }

    /// <summary>Search matches the name and the member number; status and role filters narrow the list.</summary>
    [Fact]
    public async Task List_searches_and_filters()
    {
        var s = await SeedAsync();
        await using var ctx = As(s.Staff.Id, s.Staff.Email!, workspaceId: s.Gym.Id);

        var byName = await ctx.Sender.Send(new GetGymMembersQuery(1, 50, "layla ab", null, null));
        Assert.Equal([s.Layla.Id], byName.Value!.Items.Select(r => r.UserId));

        var byNumber = await ctx.Sender.Send(new GetGymMembersQuery(1, 50, "m-0002", null, null));
        Assert.Equal([s.Omar.Id], byNumber.Value!.Items.Select(r => r.UserId));

        var pending = await ctx.Sender.Send(new GetGymMembersQuery(1, 50, null, GymMemberStatus.Pending, null));
        Assert.Equal([s.Pending.Id], pending.Value!.Items.Select(r => r.UserId));

        var admins = await ctx.Sender.Send(new GetGymMembersQuery(1, 50, null, null, "admin"));
        Assert.Equal([s.Staff.Id], admins.Value!.Items.Select(r => r.UserId));

        var wildcard = await ctx.Sender.Send(new GetGymMembersQuery(1, 50, "%", null, null));
        Assert.Empty(wildcard.Value!.Items); // a typed wildcard is literal
    }

    /// <summary>Pages are ordered by name and report the total.</summary>
    [Fact]
    public async Task List_is_paged_by_name()
    {
        var s = await SeedAsync();
        await using var ctx = As(s.Staff.Id, s.Staff.Email!, workspaceId: s.Gym.Id);

        var page1 = (await ctx.Sender.Send(new GetGymMembersQuery(1, 2, null, null, null))).Value!;
        var page2 = (await ctx.Sender.Send(new GetGymMembersQuery(2, 2, null, null, null))).Value!;

        Assert.Equal(4, page1.TotalCount);
        Assert.Equal(2, page1.TotalPages);
        Assert.Equal(["Layla Abboud", "Omar Khoury"], page1.Items.Select(r => r.DisplayName));
        Assert.Equal(["Sam Staff", "Sara Nasr"], page2.Items.Select(r => r.DisplayName));
    }

    /// <summary>The member page shows the profile, points, level and last visit; a user of another gym is a 404.</summary>
    [Fact]
    public async Task Member_page_shows_details_and_hides_other_gyms()
    {
        var s = await SeedAsync();
        var other = await SeedAsync();
        await using var ctx = As(s.Staff.Id, s.Staff.Email!, workspaceId: s.Gym.Id);

        var result = await ctx.Sender.Send(new GetGymMemberQuery(s.Layla.Id));
        Assert.True(result.IsSuccess);
        var d = result.Value!;
        Assert.Equal("M-0001", d.MemberNumber);
        Assert.Equal(GymMemberStatus.Active, d.Status);
        Assert.Equal(120, d.Points);
        Assert.Equal(700, d.LifetimePoints);
        Assert.Equal(PointsCatalog.Levels[1].Name, d.LevelName);
        Assert.NotNull(d.LastVisitAt);
        Assert.Null(d.CurrentSubscription);
        Assert.Empty(d.OpenDues);

        var fresh = (await ctx.Sender.Send(new GetGymMemberQuery(s.Sara.Id))).Value!;
        Assert.Equal(PointsCatalog.Levels[0].Name, fresh.LevelName);
        Assert.Equal(0, fresh.Points);

        var foreign = await ctx.Sender.Send(new GetGymMemberQuery(other.Layla.Id));
        Assert.False(foreign.IsSuccess);
        Assert.Equal("Member.NotFound", foreign.Error.Code);
    }

    private async Task<(Workspace Workspace, User Admin)> SeedPersonalAsync()
    {
        var personal = new Workspace { Id = Guid.NewGuid(), Name = $"home-{Uid()}", Kind = WorkspaceKind.Personal };
        await using (var seed = SeedDb())
        {
            seed.Workspaces.Add(personal);
            await seed.SaveChangesAsync();
        }

        return (personal, await AddMemberAsync(personal, "Pia", "Personal", AdminRoleId));
    }

    /// <summary>The members list is refused in a Personal workspace, even to its admin.</summary>
    [Fact]
    public async Task List_is_refused_in_a_personal_workspace()
    {
        var (personal, admin) = await SeedPersonalAsync();
        await using var ctx = As(admin.Id, admin.Email!, workspaceId: personal.Id);

        var result = await ctx.Sender.Send(new GetGymMembersQuery(1, 50, null, null, null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Gym.NotAGym", result.Error.Code);
    }

    /// <summary>The member page is refused in a Personal workspace, even to its admin.</summary>
    [Fact]
    public async Task Member_page_is_refused_in_a_personal_workspace()
    {
        var (personal, admin) = await SeedPersonalAsync();
        await using var ctx = As(admin.Id, admin.Email!, workspaceId: personal.Id);

        var result = await ctx.Sender.Send(new GetGymMemberQuery(admin.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Gym.NotAGym", result.Error.Code);
    }
}
