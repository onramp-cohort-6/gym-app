using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.CheckIn.Queries.GetCheckInStatus;
using Core.Application.Features.CheckIn.Queries.GetMyCheckIns;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;
using DomainCheckIn = Core.Domain.CheckIns.CheckIn;
using DomainStatus = Core.Domain.CheckIns.CheckInStatus;

namespace Core.Test;

/// <summary>The check-in reads (#736): today's status, my check-ins and the join code.</summary>
[Collection("Integration")]
public sealed class CheckInReadTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static Workspace NewGym() =>
        new() { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };

    private async Task<User> SeedMemberAsync(params Workspace[] gyms)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"cr-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            LastWorkspaceId = gyms[0].Id, Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        foreach (var gym in gyms)
        {
            if (!await db.Workspaces.AnyAsync(w => w.Id == gym.Id))
                db.Workspaces.Add(gym);
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
        }

        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Guid> AddCheckInAsync(Workspace gym, User member, DateTimeOffset at, DateOnly localDate,
        DomainStatus status = DomainStatus.Accepted, params (string Source, int Points)[] points)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        scope.UseWorkspace(gym.Id);
        await using var db = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);
        var id = Guid.NewGuid();
        db.CheckIns.Add(new DomainCheckIn
        {
            Id = id, WorkspaceId = gym.Id, UserId = member.Id, CheckedInAt = at, LocalDate = localDate, Status = status,
            RefusalReason = status == DomainStatus.Refused ? Core.Domain.CheckIns.CheckInRefusalReason.TooFar : null,
        });
        foreach (var (source, amount) in points)
        {
            db.PointTransactions.Add(new PointTransaction
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = member.Id, Points = amount, Reason = PointReason.Rule,
                SourceType = source, SourceId = id, IdempotencyKey = Uid(), OccurredAt = at,
            });
        }

        await db.SaveChangesAsync();
        return id;
    }

    /// <summary>A check-in late on the gym's yesterday does not count today, whatever its UTC date; one made today does.</summary>
    [Fact]
    public async Task Status_uses_the_gym_local_day()
    {
        var gym = NewGym();
        var member = await SeedMemberAsync(gym);
        var today = GymTime.Today(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(gym.TimeZone!));
        await AddCheckInAsync(gym, member, DateTimeOffset.UtcNow.AddDays(-1), today.AddDays(-1));

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var before = (await ctx.Sender.Send(new GetCheckInStatusQuery())).Value!;
        await AddCheckInAsync(gym, member, DateTimeOffset.UtcNow, today);
        var after = (await ctx.Sender.Send(new GetCheckInStatusQuery())).Value!;

        Assert.False(before.CheckedInToday);
        Assert.Null(before.CheckedInAt);
        Assert.True(after.CheckedInToday);
        Assert.NotNull(after.CheckedInAt);
    }

    /// <summary>Only accepted check-ins of the caller in the session gym are listed, newest first across pages, each with its own points.</summary>
    [Fact]
    public async Task My_check_ins_hide_refused_attempts_and_other_gyms()
    {
        var (gym, otherGym) = (NewGym(), NewGym());
        var member = await SeedMemberAsync(gym, otherGym);
        var now = DateTimeOffset.UtcNow;
        var date = DateOnly.FromDateTime(now.UtcDateTime);
        var older = await AddCheckInAsync(gym, member, now.AddDays(-2), date.AddDays(-2), points: [("CheckIn", 10), ("Comeback", 40)]);
        var newer = await AddCheckInAsync(gym, member, now.AddDays(-1), date.AddDays(-1), points: ("CheckIn", 10));
        await AddCheckInAsync(gym, member, now, date, DomainStatus.Refused);
        await AddCheckInAsync(otherGym, member, now, date, points: ("CheckIn", 10));

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var first = (await ctx.Sender.Send(new GetMyCheckInsQuery(null, 1))).Value!;
        var second = (await ctx.Sender.Send(new GetMyCheckInsQuery(first.NextCursor, 1))).Value!;

        Assert.Equal((newer, 10), (first.Items.Single().Id, first.Items.Single().PointsEarned));
        Assert.Equal((older, 50), (second.Items.Single().Id, second.Items.Single().PointsEarned));
        Assert.Null(second.NextCursor);
    }

    /// <summary>
    /// Through the real pipeline: the join code is 403 without <c>checkin.manage</c>, and a member whose membership is
    /// Pending gets 401 on the status and the history.
    /// </summary>
    [Fact]
    public async Task Join_code_needs_the_permission_and_pending_members_are_refused()
    {
        var gym = NewGym();
        var member = await SeedMemberAsync(gym);
        string token;
        await using (var ctx = AsAnon())
        {
            var user = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(member.Id);
            token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(user!, gym.Id)).AccessToken;
        }

        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        async Task<HttpStatusCode> GetAsync(string path)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/" + path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return (await api.Client.SendAsync(request)).StatusCode;
        }

        Assert.Equal(HttpStatusCode.Forbidden, await GetAsync("gyms/mine/join-code"));

        await using (var db = SeedDb())
        {
            await db.WorkspaceMemberships.Where(m => m.UserId == member.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, MembershipStatus.Pending).SetProperty(m => m.IsActive, false));
        }

        Assert.Equal(HttpStatusCode.Unauthorized, await GetAsync("check-ins/status"));
        Assert.Equal(HttpStatusCode.Unauthorized, await GetAsync("me/check-ins"));
    }
}
