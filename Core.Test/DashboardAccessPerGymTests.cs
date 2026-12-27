using Core.Application.Features.Auth.Queries.GetMyWorkspaces;
using Core.Application.Features.Auth.Queries.GetUserWorkspaces;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// <c>GET /auth/my-workspaces</c> and <c>GET /users/{id}/workspaces</c> say per gym whether the person could open the staff
/// dashboard there (<c>hasDashboardAccess</c>), so the no-access screen no longer has to guess by role id.
/// </summary>
[Collection("Integration")]
public sealed class DashboardAccessPerGymTests(PgContainerFixture pg) : IntegrationTestBase(pg), IAsyncLifetime
{
    private readonly List<Guid> _roleIds = [];

    /// <inheritdoc />
    public Task InitializeAsync() => Task.CompletedTask;

    /// <summary>Removes the custom roles this test made: the database is shared, and a leftover role holding <c>dashboard.access</c> breaks the role seed tests.</summary>
    public async Task DisposeAsync()
    {
        await using var db = SeedDb();
        await db.WorkspaceMemberships.Where(m => _roleIds.Contains(m.RoleId)).ExecuteDeleteAsync();
        await db.Set<RolePermission>().Where(rp => _roleIds.Contains(rp.RoleId)).ExecuteDeleteAsync();
        await db.Roles.Where(r => _roleIds.Contains(r.Id)).ExecuteDeleteAsync();
    }

    private async Task<User> SeedUserAsync(bool platformAdmin = false)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"dash-{Uid()}@test.local", FirstName = "Dash", PasswordHash = "x", IsActive = true,
            EmailVerified = true, IsPlatformAdmin = platformAdmin,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Workspace> JoinAsync(User user, WorkspaceKind kind, Guid roleId)
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"{kind}-{Uid()}", Kind = kind, TimeZone = "Asia/Beirut" };
        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = workspace.Id, RoleId = roleId, IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow.AddDays(-5),
        });
        await db.SaveChangesAsync();
        return workspace;
    }

    /// <summary>A custom role, in no workspace in particular, with or without <c>dashboard.access</c>.</summary>
    private async Task<Guid> SeedRoleAsync(bool withDashboard)
    {
        var role = new Role { Id = Guid.NewGuid(), Name = $"Custom-{Uid()}", Level = 5 };
        if (withDashboard)
            role.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = PermissionCatalog.Ids.DashboardAccess });
        await using var db = SeedDb();
        db.Roles.Add(role);
        await db.SaveChangesAsync();
        _roleIds.Add(role.Id);
        return role.Id;
    }

    private async Task<IReadOnlyList<WorkspaceMembershipResponse>> MineAsync(User user, Guid? sessionWorkspaceId = null)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: sessionWorkspaceId);
        var result = await ctx.Sender.Send(new GetMyWorkspacesQuery());
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);
        return result.Value!;
    }

    /// <summary>Per gym: Admin and Manager roles and a custom role with the permission get true; the Member role and a custom role without it get false.</summary>
    [Fact]
    public async Task Each_gym_says_whether_the_role_grants_the_dashboard()
    {
        var user = await SeedUserAsync();
        var asAdmin = await JoinAsync(user, WorkspaceKind.Managed, AdminRoleId);
        var asManager = await JoinAsync(user, WorkspaceKind.Managed, GymRoles.ManagerId);
        var asMember = await JoinAsync(user, WorkspaceKind.Managed, GymRoles.MemberId);
        var asCustomWith = await JoinAsync(user, WorkspaceKind.Managed, await SeedRoleAsync(withDashboard: true));
        var asCustomWithout = await JoinAsync(user, WorkspaceKind.Managed, await SeedRoleAsync(withDashboard: false));

        var mine = await MineAsync(user);

        Assert.True(mine.Single(w => w.WorkspaceId == asAdmin.Id).HasDashboardAccess);
        Assert.True(mine.Single(w => w.WorkspaceId == asManager.Id).HasDashboardAccess);
        Assert.False(mine.Single(w => w.WorkspaceId == asMember.Id).HasDashboardAccess);
        Assert.True(mine.Single(w => w.WorkspaceId == asCustomWith.Id).HasDashboardAccess);
        Assert.False(mine.Single(w => w.WorkspaceId == asCustomWithout.Id).HasDashboardAccess);
    }

    /// <summary>An Admin of their own Personal workspace has no dashboard there (a Personal workspace grants no gym permission), while their gym says true.</summary>
    [Fact]
    public async Task A_personal_workspace_never_has_dashboard_access_for_an_ordinary_user()
    {
        var user = await SeedUserAsync();
        var personal = await JoinAsync(user, WorkspaceKind.Personal, AdminRoleId);
        var gym = await JoinAsync(user, WorkspaceKind.Managed, AdminRoleId);

        var mine = await MineAsync(user);

        Assert.False(mine.Single(w => w.WorkspaceId == personal.Id).HasDashboardAccess);
        Assert.True(mine.Single(w => w.WorkspaceId == gym.Id).HasDashboardAccess);
    }

    /// <summary>A platform admin holds every permission, so every one of their workspaces says true, even as a plain Member and in a Personal one.</summary>
    [Fact]
    public async Task A_platform_admin_has_access_in_every_workspace()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var asMember = await JoinAsync(admin, WorkspaceKind.Managed, GymRoles.MemberId);
        var personal = await JoinAsync(admin, WorkspaceKind.Personal, AdminRoleId);

        var mine = await MineAsync(admin);

        Assert.True(mine.Single(w => w.WorkspaceId == asMember.Id).HasDashboardAccess);
        Assert.True(mine.Single(w => w.WorkspaceId == personal.Id).HasDashboardAccess);
    }

    /// <summary>The flag does not depend on the gym being usable: a suspended gym still says what the role grants (the usable flag is separate).</summary>
    [Fact]
    public async Task A_suspended_gym_keeps_the_role_answer_and_says_it_is_not_usable()
    {
        var user = await SeedUserAsync();
        var gym = await JoinAsync(user, WorkspaceKind.Managed, AdminRoleId);
        var session = await JoinAsync(user, WorkspaceKind.Managed, GymRoles.MemberId); // the usable gym the session sits in
        await using (var db = SeedDb())
        {
            var w = db.Workspaces.Single(x => x.Id == gym.Id);
            w.IsSuspended = true;
            w.SuspendedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
        }

        var row = (await MineAsync(user, session.Id)).Single(w => w.WorkspaceId == gym.Id);

        Assert.True(row.HasDashboardAccess);
        Assert.False(row.IsWorkspaceActive);
    }

    /// <summary>
    /// The platform admin's view of ANOTHER person's gyms shows that person's access, not the admin's: a plain member
    /// of a gym reads false (although the admin would read true), staff read true, and a platform-admin target reads true.
    /// </summary>
    [Fact]
    public async Task The_admin_view_of_another_user_shows_that_users_access()
    {
        var viewer = await SeedUserAsync(platformAdmin: true);
        var member = await SeedUserAsync();
        var staff = await SeedUserAsync();
        var otherAdmin = await SeedUserAsync(platformAdmin: true);
        var memberGym = await JoinAsync(member, WorkspaceKind.Managed, GymRoles.MemberId);
        var staffGym = await JoinAsync(staff, WorkspaceKind.Managed, GymRoles.ManagerId);
        var adminGym = await JoinAsync(otherAdmin, WorkspaceKind.Managed, GymRoles.MemberId);

        await using var ctx = As(viewer.Id, viewer.Email!);
        var ofMember = await ctx.Sender.Send(new GetUserWorkspacesQuery(member.Id));
        var ofStaff = await ctx.Sender.Send(new GetUserWorkspacesQuery(staff.Id));
        var ofAdmin = await ctx.Sender.Send(new GetUserWorkspacesQuery(otherAdmin.Id));

        Assert.False(ofMember.Value!.Single(w => w.WorkspaceId == memberGym.Id).HasDashboardAccess);
        Assert.True(ofStaff.Value!.Single(w => w.WorkspaceId == staffGym.Id).HasDashboardAccess);
        Assert.True(ofAdmin.Value!.Single(w => w.WorkspaceId == adminGym.Id).HasDashboardAccess);
    }

    /// <summary>Another person's gyms never show up in my list, and my flag is mine: a plain member next to a staff person sees only their own gym.</summary>
    [Fact]
    public async Task My_list_has_only_my_gyms_and_my_flag()
    {
        var member = await SeedUserAsync();
        var staff = await SeedUserAsync();
        var memberGym = await JoinAsync(member, WorkspaceKind.Managed, GymRoles.MemberId);
        var staffGym = await JoinAsync(staff, WorkspaceKind.Managed, AdminRoleId);

        var mine = await MineAsync(member);

        Assert.Equal([memberGym.Id], mine.Select(w => w.WorkspaceId));
        Assert.DoesNotContain(mine, w => w.WorkspaceId == staffGym.Id);
        Assert.False(mine.Single().HasDashboardAccess);
    }
}
