using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Common.Authorization;
using Core.Application.Features.Gyms.Queries.GetGymMember;
using Core.Application.Features.Users.Commands.UpdateUser;
using Core.Application.Features.Workspaces.Commands.AcceptWorkspaceInvite;
using Core.Application.Features.Workspaces.Commands.AddWorkspaceMember;
using Core.Application.Features.Workspaces.Commands.InviteWorkspaceMember;
using Core.Application.Features.Workspaces.Commands.LeaveWorkspace;
using Core.Application.Features.Workspaces.Commands.RemoveWorkspaceMember;
using Core.Application.Features.Workspaces.Commands.SetWorkspaceDomains;
using Core.Application.Features.Workspaces.Commands.UpdateWorkspaceMemberRole;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceFlaggedMembers;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceMembers;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence.Repositories;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// A person who joined again holds an old Rejected or Left row next to the current one (ER v4.2). Every place that
/// acts on "the" membership must take the current row (Active, then Pending, then newest), never the old one.
/// Each test seeds the old row with an EARLIER join date, so a "first row" lookup would pick it.
/// </summary>
[Collection("Integration")]
public sealed class CurrentMembershipRowTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private sealed record Seeded(Guid WorkspaceId, User Admin, User Platform);

    private async Task<Seeded> SeedAsync(WorkspaceKind kind = WorkspaceKind.Personal)
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"Gym-{Uid()}", Kind = kind, TimeZone = "Asia/Beirut" };
        var admin = NewUser("Admin");
        var platform = NewUser("Platform");
        platform.IsPlatformAdmin = true;
        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, platform);
        foreach (var u in new[] { admin, platform })
            db.WorkspaceMemberships.Add(Row(u.Id, workspace.Id, AdminRoleId, MembershipStatus.Active, 100));
        await db.SaveChangesAsync();
        return new Seeded(workspace.Id, admin, platform);
    }

    private static User NewUser(string first, string? email = null)
    {
        var id = Guid.NewGuid();
        return new User
        {
            Id = id, Email = email ?? $"{first.ToLower()}-{Guid.NewGuid():N}@test.local", FirstName = first, PasswordHash = "x",
            IsActive = true, EmailVerified = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
    }

    private static WorkspaceMembership Row(Guid userId, Guid workspaceId, Guid roleId, MembershipStatus status, int joinedDaysAgo, bool? isActive = null) => new()
    {
        Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspaceId, RoleId = roleId, Status = status,
        IsActive = isActive ?? status == MembershipStatus.Active, JoinedAt = DateTimeOffset.UtcNow.AddDays(-joinedDaysAgo),
    };

    /// <summary>A person with an old row (60 days ago) and a current Active row (10 days ago).</summary>
    private async Task<(User User, Guid OldId, Guid CurrentId)> SeedRejoinedAsync(Seeded s, MembershipStatus oldStatus)
    {
        var user = NewUser("Rejoined");
        var old = Row(user.Id, s.WorkspaceId, UserRoleId, oldStatus, 60);
        var current = Row(user.Id, s.WorkspaceId, UserRoleId, MembershipStatus.Active, 10);
        user.LastWorkspaceId = s.WorkspaceId;
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.AddRange(old, current);
        await db.SaveChangesAsync();
        return (user, old.Id, current.Id);
    }

    private async Task AddOtherWorkspaceAsync(Guid userId)
    {
        var other = new Workspace { Id = Guid.NewGuid(), Name = $"Other-{Uid()}" };
        await using var db = SeedDb();
        db.Workspaces.Add(other);
        db.WorkspaceMemberships.Add(Row(userId, other.Id, UserRoleId, MembershipStatus.Active, 5));
        await db.SaveChangesAsync();
    }

    /// <summary>The shared rule picks Active over Pending over history, and the newest of two history rows.</summary>
    [Fact]
    public void Find_prefers_active_then_pending_then_newest()
    {
        var u = Guid.NewGuid();
        var ws = Guid.NewGuid();
        var left = Row(u, ws, UserRoleId, MembershipStatus.Left, 90);
        var rejected = Row(u, ws, UserRoleId, MembershipStatus.Rejected, 30);
        var pending = Row(u, ws, UserRoleId, MembershipStatus.Pending, 80);
        var active = Row(u, ws, UserRoleId, MembershipStatus.Active, 120);

        Assert.Same(rejected, CurrentMembership.Find([left, rejected], u));
        Assert.Same(pending, CurrentMembership.Find([left, rejected, pending], u));
        Assert.Same(active, CurrentMembership.Find([left, rejected, pending, active], u));
        // A withdrawn request is newer than the Left row and still does not stand in for it.
        var cancelled = Row(u, ws, UserRoleId, MembershipStatus.Cancelled, 1);
        Assert.Same(left, CurrentMembership.Find([cancelled, left], u));
        Assert.Same(cancelled, CurrentMembership.Find([cancelled], u));
        Assert.Null(CurrentMembership.Find([left], Guid.NewGuid()));
    }

    /// <summary>The repository lookup and the member detail pick the same row as the shared rule.</summary>
    [Fact]
    public async Task Repository_lookup_and_member_detail_use_the_same_row_as_the_rule()
    {
        var s = await SeedAsync(WorkspaceKind.Managed);
        var (user, _, currentId) = await SeedRejoinedAsync(s, MembershipStatus.Rejected);

        await using var db = SeedDb();
        var rows = await db.WorkspaceMemberships.AsNoTracking().Where(m => m.UserId == user.Id).ToListAsync();
        Assert.Equal(currentId, CurrentMembership.Find(rows, user.Id)!.Id);

        var repo = new WorkspaceMembershipRepository(db, NullLogger<WorkspaceMembershipRepository>.Instance);
        Assert.Equal(currentId, (await repo.GetAsync(user.Id, s.WorkspaceId))!.Id);

        await using var ctx = As(s.Admin.Id, s.Admin.Email!, workspaceId: s.WorkspaceId);
        var detail = await ctx.Sender.Send(new GetGymMemberQuery(user.Id));
        Assert.True(detail.IsSuccess, detail.IsSuccess ? "" : detail.Error.Code);
        Assert.Equal("Active", detail.Value!.Status.ToString());
    }

    /// <summary>Changing a role acts on the Active row and leaves the old Left row as it was.</summary>
    [Fact]
    public async Task UpdateRole_changes_the_current_row_not_the_old_left_one()
    {
        var s = await SeedAsync();
        var (user, oldId, currentId) = await SeedRejoinedAsync(s, MembershipStatus.Left);

        await using var ctx = As(s.Admin.Id, s.Admin.Email!, workspaceId: s.WorkspaceId);
        var result = await ctx.Sender.Send(new UpdateWorkspaceMemberRoleCommand(s.WorkspaceId, user.Id, AdminRoleId));
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);

        await using var db = SeedDb();
        Assert.Equal(AdminRoleId, db.WorkspaceMemberships.Single(m => m.Id == currentId).RoleId);
        Assert.Equal(UserRoleId, db.WorkspaceMemberships.Single(m => m.Id == oldId).RoleId);
    }

    /// <summary>Removing a member deletes the Active row; the old Rejected row stays as history.</summary>
    [Fact]
    public async Task Remove_deletes_the_current_row_not_the_old_rejected_one()
    {
        var s = await SeedAsync();
        var (user, oldId, currentId) = await SeedRejoinedAsync(s, MembershipStatus.Rejected);
        await AddOtherWorkspaceAsync(user.Id);

        await using var ctx = As(s.Admin.Id, s.Admin.Email!, workspaceId: s.WorkspaceId);
        var result = await ctx.Sender.Send(new RemoveWorkspaceMemberCommand(s.WorkspaceId, user.Id));
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);

        await using var db = SeedDb();
        Assert.False(db.WorkspaceMemberships.Any(m => m.Id == currentId));
        Assert.True(db.WorkspaceMemberships.Any(m => m.Id == oldId));
    }

    /// <summary>Leaving deletes the Active row, not the older Rejected row that sorts first.</summary>
    [Fact]
    public async Task Leave_deletes_the_current_row_not_the_old_rejected_one()
    {
        var s = await SeedAsync();
        var (user, oldId, currentId) = await SeedRejoinedAsync(s, MembershipStatus.Rejected);
        await AddOtherWorkspaceAsync(user.Id);

        await using var ctx = As(user.Id, user.Email!, workspaceId: s.WorkspaceId);
        var result = await ctx.Sender.Send(new LeaveWorkspaceCommand(s.WorkspaceId));
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);

        await using var db = SeedDb();
        Assert.False(db.WorkspaceMemberships.Any(m => m.Id == currentId));
        Assert.True(db.WorkspaceMemberships.Any(m => m.Id == oldId));
    }

    /// <summary>The user update changes the role on the current row, not on the old Rejected one.</summary>
    [Fact]
    public async Task UpdateUser_changes_the_role_of_the_current_row()
    {
        var s = await SeedAsync();
        var (user, oldId, currentId) = await SeedRejoinedAsync(s, MembershipStatus.Rejected);

        await using var ctx = As(s.Platform.Id, s.Platform.Email!, workspaceId: s.WorkspaceId);
        var result = await ctx.Sender.Send(new UpdateUserCommand(user.Id, null, null, AdminRoleId, s.WorkspaceId,
            null, null, null, null, null, null, null));
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);

        await using var db = SeedDb();
        Assert.Equal(AdminRoleId, db.WorkspaceMemberships.Single(m => m.Id == currentId).RoleId);
        Assert.Equal(UserRoleId, db.WorkspaceMemberships.Single(m => m.Id == oldId).RoleId);
    }

    /// <summary>
    /// The admin members list shows Active rows once each: a Left, Rejected or waiting person is not listed, but a
    /// deactivated or suspended member (Status Active, IsActive false) still is, so staff can turn them back on.
    /// </summary>
    [Fact]
    public async Task Members_list_filters_on_status_and_keeps_a_deactivated_member()
    {
        var s = await SeedAsync();
        var (rejoined, _, _) = await SeedRejoinedAsync(s, MembershipStatus.Left);
        var gone = NewUser("Gone");
        var waiting = NewUser("Waiting");
        var rejected = NewUser("Rejected");
        var suspended = NewUser("Suspended");
        await using (var db = SeedDb())
        {
            db.Users.AddRange(gone, waiting, rejected, suspended);
            db.WorkspaceMemberships.AddRange(
                Row(gone.Id, s.WorkspaceId, UserRoleId, MembershipStatus.Left, 40),
                Row(waiting.Id, s.WorkspaceId, UserRoleId, MembershipStatus.Pending, 1),
                Row(rejected.Id, s.WorkspaceId, UserRoleId, MembershipStatus.Rejected, 20),
                Row(suspended.Id, s.WorkspaceId, UserRoleId, MembershipStatus.Active, 30, isActive: false));
            await db.SaveChangesAsync();
        }

        await using var ctx = As(s.Admin.Id, s.Admin.Email!, workspaceId: s.WorkspaceId);
        var result = await ctx.Sender.Send(new GetWorkspaceMembersQuery(s.WorkspaceId));
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);

        var ids = result.Value!.Items.Select(i => i.UserId).ToList();
        Assert.Equal(1, ids.Count(id => id == rejoined.Id));
        Assert.Contains(suspended.Id, ids);
        Assert.DoesNotContain(gone.Id, ids);
        Assert.DoesNotContain(waiting.Id, ids);
        Assert.DoesNotContain(rejected.Id, ids);
        Assert.Equal(4, result.Value.TotalCount); // admin, platform admin, rejoined, suspended
    }

    /// <summary>A person with only an old Left row is not flagged for a domain and not counted when the domains change.</summary>
    [Fact]
    public async Task Flagged_members_and_domain_count_ignore_left_rows()
    {
        var s = await SeedAsync(WorkspaceKind.Managed);
        var left = NewUser("Left", $"left-{Uid()}@elsewhere.test");
        var member = NewUser("Member", $"m-{Uid()}@elsewhere.test");
        await using (var db = SeedDb())
        {
            db.Users.AddRange(left, member);
            db.WorkspaceMemberships.AddRange(
                Row(left.Id, s.WorkspaceId, UserRoleId, MembershipStatus.Left, 40),
                Row(member.Id, s.WorkspaceId, UserRoleId, MembershipStatus.Active, 10));
            var ws = await db.Workspaces.SingleAsync(w => w.Id == s.WorkspaceId);
            ws.AllowedDomains = ["test.local"];
            await db.SaveChangesAsync();
        }

        await using var ctx = As(s.Admin.Id, s.Admin.Email!, workspaceId: s.WorkspaceId);
        var flagged = await ctx.Sender.Send(new GetWorkspaceFlaggedMembersQuery(s.WorkspaceId));
        Assert.True(flagged.IsSuccess, flagged.IsSuccess ? "" : flagged.Error.Code);
        Assert.Equal([member.Id], flagged.Value!.Select(f => f.UserId));

        var domains = await ctx.Sender.Send(new SetWorkspaceDomainsCommand(s.WorkspaceId, ["test.local"]));
        Assert.True(domains.IsSuccess, domains.IsSuccess ? "" : domains.Error.Code);
        Assert.Equal(1, domains.Value!.FlaggedMembers);
    }

    /// <summary>An admin can add a person whose only row is Rejected or Left (a new row is made); an Active or waiting person stays 409.</summary>
    [Theory]
    [InlineData(MembershipStatus.Rejected, true)]
    [InlineData(MembershipStatus.Left, true)]
    [InlineData(MembershipStatus.Pending, false)]
    [InlineData(MembershipStatus.Active, false)]
    public async Task Add_member_allows_rejected_and_left_but_not_active_or_pending(MembershipStatus existing, bool allowed)
    {
        var s = await SeedAsync();
        var person = NewUser("Person");
        await using (var db = SeedDb())
        {
            db.Users.Add(person);
            db.WorkspaceMemberships.Add(Row(person.Id, s.WorkspaceId, UserRoleId, existing, 40));
            await db.SaveChangesAsync();
        }

        await using var ctx = As(s.Admin.Id, s.Admin.Email!, workspaceId: s.WorkspaceId);
        var result = await ctx.Sender.Send(new AddWorkspaceMemberCommand(s.WorkspaceId, person.Email!, UserRoleId));

        await using var check = SeedDb();
        var rows = check.WorkspaceMemberships.Count(m => m.UserId == person.Id && m.WorkspaceId == s.WorkspaceId);
        Assert.Equal(allowed, result.IsSuccess);
        if (!allowed) Assert.Equal("Workspace.AlreadyMember", result.Error!.Code);
        Assert.Equal(allowed ? 2 : 1, rows);
    }

    /// <summary>Inviting an existing account follows the same rule: a Left person is added again, a waiting person is 409.</summary>
    [Theory]
    [InlineData(MembershipStatus.Left, true)]
    [InlineData(MembershipStatus.Pending, false)]
    public async Task Invite_existing_account_allows_left_but_not_pending(MembershipStatus existing, bool allowed)
    {
        var s = await SeedAsync();
        var person = NewUser("Person");
        await using (var db = SeedDb())
        {
            db.Users.Add(person);
            db.WorkspaceMemberships.Add(Row(person.Id, s.WorkspaceId, UserRoleId, existing, 40));
            await db.SaveChangesAsync();
        }

        await using var ctx = As(s.Admin.Id, s.Admin.Email!, workspaceId: s.WorkspaceId);
        var result = await ctx.Sender.Send(new InviteWorkspaceMemberCommand(s.WorkspaceId, person.Email!, UserRoleId));

        await using var check = SeedDb();
        Assert.Equal(allowed, result.IsSuccess);
        if (!allowed) Assert.Equal("Workspace.AlreadyMember", result.Error!.Code);
        Assert.Equal(allowed ? 2 : 1, check.WorkspaceMemberships.Count(m => m.UserId == person.Id && m.WorkspaceId == s.WorkspaceId));
    }

    /// <summary>Accepting an invite works for an account with an old Left row (a new row is made) and is 409 for a waiting one.</summary>
    [Theory]
    [InlineData(MembershipStatus.Left, true)]
    [InlineData(MembershipStatus.Pending, false)]
    public async Task Accept_invite_allows_left_but_not_pending(MembershipStatus existing, bool allowed)
    {
        var s = await SeedAsync();
        var email = $"invitee-{Uid()}@test.local";

        await using var adminCtx = As(s.Admin.Id, s.Admin.Email!, workspaceId: s.WorkspaceId);
        var capture = adminCtx.Get<CapturingEmailSender>();
        var invite = await adminCtx.Sender.Send(new InviteWorkspaceMemberCommand(s.WorkspaceId, email, UserRoleId));
        Assert.True(invite.IsSuccess, invite.IsSuccess ? "" : invite.Error.Code);
        var rawToken = ExtractTokenFromInviteEmail(capture.LastBody!);

        // The account appears after the invite was sent, already holding an old (or waiting) row.
        var person = NewUser("Invitee", email);
        await using (var db = SeedDb())
        {
            db.Users.Add(person);
            db.WorkspaceMemberships.Add(Row(person.Id, s.WorkspaceId, UserRoleId, existing, 40));
            await db.SaveChangesAsync();
        }

        await using var acceptCtx = AsAnon();
        var result = await acceptCtx.Sender.Send(new AcceptWorkspaceInviteCommand(rawToken, null, null, null));

        await using var check = SeedDb();
        Assert.Equal(allowed, result.IsSuccess);
        if (!allowed) Assert.Equal("Workspace.AlreadyMember", result.Error!.Code);
        Assert.Equal(allowed ? 2 : 1, check.WorkspaceMemberships.Count(m => m.UserId == person.Id && m.WorkspaceId == s.WorkspaceId));
    }

    private static string ExtractTokenFromInviteEmail(string body)
    {
        const string marker = "/invite/";
        var start = body.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        var end = body.IndexOfAny(['\n', ' ', '"', '<'], start);
        if (end < 0) end = body.Length;
        return Uri.UnescapeDataString(body[start..end]);
    }
}
