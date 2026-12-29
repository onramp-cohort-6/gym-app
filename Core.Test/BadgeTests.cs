using Microsoft.EntityFrameworkCore;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Points.Badges;
using Core.Application.Features.Points.Jobs;
using Core.Application.Features.Points.Queries.GetMyBadges;
using Core.Domain.Challenges;
using Core.Domain.CheckIns;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M4.7-B: the eight badges. Each rule earns its badge only for the member who qualifies, a badge is awarded once (also when the
/// check runs again), progress is reported for the ones not earned yet, and the nightly badge job awards without a check-in.
/// </summary>
[Collection("Integration")]
public sealed class BadgeTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly TimeZoneInfo Beirut = GymTime.ResolveZone("Asia/Beirut").Value!;
    private static DateOnly Today => GymTime.Today(DateTimeOffset.UtcNow, Beirut);

    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"bd-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<User> SeedMemberAsync(Workspace gym, int streakWeeks = 0, Guid? referredBy = null)
    {
        var id = Guid.NewGuid();
        var member = new User { Id = id, Email = $"bd-{Uid()}@test.local", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id } };
        await using var db = SeedDb();
        db.Users.Add(member);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = GymRoles.MemberId, IsActive = true, Status = MembershipStatus.Active,
            JoinedAt = DateTimeOffset.UtcNow, ReferredByUserId = referredBy,
        });
        db.MemberPoints.Add(new MemberPoints { WorkspaceId = gym.Id, UserId = id, StreakWeeks = streakWeeks });
        await db.SaveChangesAsync();
        return member;
    }

    private async Task CheckInAsync(Workspace gym, User member, DateOnly day)
    {
        await using var db = SeedDb();
        db.CheckIns.Add(new CheckIn
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = member.Id, LocalDate = day, Status = CheckInStatus.Accepted,
            CheckedInAt = GymTime.ToUtcLenient(day, new TimeOnly(18, 0), Beirut),
        });
        await db.SaveChangesAsync();
    }

    private async Task JoinChallengeAsync(Workspace gym, User member, ChallengeStatus status, int? finalRank)
    {
        var challenge = new Challenge
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, Title = "T", Description = "D", Status = status,
            StartsAt = DateTimeOffset.UtcNow.AddDays(-30), EndsAt = DateTimeOffset.UtcNow.AddDays(-1), CreatedByUserId = member.Id,
        };
        await using var db = SeedDb();
        db.Challenges.Add(challenge);
        db.ChallengeParticipants.Add(new ChallengeParticipant
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, ChallengeId = challenge.Id, UserId = member.Id, JoinedAt = DateTimeOffset.UtcNow.AddDays(-20), FinalRank = finalRank,
        });
        await db.SaveChangesAsync();
    }

    private async Task<List<string>> EarnedCodesAsync(Workspace gym, User member)
    {
        await using var db = SeedDb();
        return await db.UserBadges.IgnoreQueryFilters().Where(b => b.WorkspaceId == gym.Id && b.UserId == member.Id)
            .Join(db.Badges, b => b.BadgeId, b => b.Id, (_, badge) => badge.Code).OrderBy(c => c).ToListAsync();
    }

    private async Task<IReadOnlyList<Core.Application.Features.Points.Contracts.EarnedBadgeDto>> CheckAsync(Workspace gym, User member)
    {
        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        // The request pipeline sets the session gym when the caller is resolved; a direct call has to say which gym it is in.
        ctx.Get<ITenantScope>().UseWorkspace(gym.Id);
        return await ctx.Get<IBadgeAwarder>().CheckAsync(gym.Id, member.Id);
    }

    /// <summary>The numbers behind every rule: targets, progress capped at the target, and Training Buddy waiting for partnerships.</summary>
    [Fact]
    public void Rules_report_progress_and_targets()
    {
        var facts = new BadgeFacts(AcceptedCheckIns: 5, StreakWeeks: 6, HasComeback: false, BuddyDays: 0, ActiveReferrals: 0, FinishedChallenges: 1, PodiumFinishes: 0);

        Assert.Equal((1, 1), BadgeRules.Progress("FirstStep", facts));
        Assert.Equal((4, 4), BadgeRules.Progress("Regular", facts));
        Assert.Equal((6, 12), BadgeRules.Progress("IronHabit", facts));
        Assert.Equal((0, 1), BadgeRules.Progress("Comeback", facts));
        Assert.Equal((0, 1), BadgeRules.Progress("TrainingBuddy", facts));
        Assert.Equal((1, 1), BadgeRules.Progress("Challenger", facts));
        Assert.False(BadgeRules.Qualifies("Podium", facts));
    }

    /// <summary>The first check-in earns First Step only, a second check always adds nothing, and a member with no check-in earns nothing.</summary>
    [Fact]
    public async Task First_step_is_awarded_once()
    {
        var gym = await SeedGymAsync();
        var active = await SeedMemberAsync(gym);
        var idle = await SeedMemberAsync(gym);
        await CheckInAsync(gym, active, Today);

        var first = await CheckAsync(gym, active);
        var second = await CheckAsync(gym, active);
        await CheckAsync(gym, idle);

        Assert.Equal("FirstStep", Assert.Single(first).Code);
        Assert.Empty(second);
        Assert.Equal(["FirstStep"], await EarnedCodesAsync(gym, active));
        Assert.Empty(await EarnedCodesAsync(gym, idle));
    }

    /// <summary>Regular needs a 4-week streak and Iron Habit 12; a 5-week streak earns Regular only.</summary>
    [Fact]
    public async Task Regular_and_iron_habit_follow_the_streak_weeks()
    {
        var gym = await SeedGymAsync();
        var five = await SeedMemberAsync(gym, streakWeeks: 5);
        var twelve = await SeedMemberAsync(gym, streakWeeks: 12);
        var three = await SeedMemberAsync(gym, streakWeeks: 3);

        foreach (var m in new[] { five, twelve, three }) await CheckAsync(gym, m);

        Assert.Equal(["Regular"], await EarnedCodesAsync(gym, five));
        Assert.Equal(["IronHabit", "Regular"], await EarnedCodesAsync(gym, twelve));
        Assert.Empty(await EarnedCodesAsync(gym, three));
    }

    /// <summary>A check-in 14 or more days after the previous one earns Comeback; 13 days does not.</summary>
    [Fact]
    public async Task Comeback_needs_a_break_of_fourteen_days()
    {
        var gym = await SeedGymAsync();
        var back = await SeedMemberAsync(gym);
        var short13 = await SeedMemberAsync(gym);
        await CheckInAsync(gym, back, Today.AddDays(-20));
        await CheckInAsync(gym, back, Today.AddDays(-4));
        await CheckInAsync(gym, short13, Today.AddDays(-17));
        await CheckInAsync(gym, short13, Today.AddDays(-4));

        await CheckAsync(gym, back);
        await CheckAsync(gym, short13);

        Assert.Equal(["Comeback", "FirstStep"], await EarnedCodesAsync(gym, back));
        Assert.Equal(["FirstStep"], await EarnedCodesAsync(gym, short13));
    }

    /// <summary>Recruiter counts an Active member who joined with my code and checked in within 30 days; a friend who never checked in does not count.</summary>
    [Fact]
    public async Task Recruiter_needs_a_referred_member_who_checked_in()
    {
        var gym = await SeedGymAsync();
        var recruiter = await SeedMemberAsync(gym);
        var noShow = await SeedMemberAsync(gym);
        var friend = await SeedMemberAsync(gym, referredBy: recruiter.Id);
        await SeedMemberAsync(gym, referredBy: noShow.Id);
        await CheckInAsync(gym, friend, Today);

        await CheckAsync(gym, recruiter);
        await CheckAsync(gym, noShow);

        Assert.Equal(["Recruiter"], await EarnedCodesAsync(gym, recruiter));
        Assert.Empty(await EarnedCodesAsync(gym, noShow));
    }

    /// <summary>A finished challenge earns Challenger, a top-3 place also Podium; a challenge still running earns nothing, and fourth place earns Challenger only.</summary>
    [Fact]
    public async Task Challenger_and_podium_come_from_finished_challenges()
    {
        var gym = await SeedGymAsync();
        var winner = await SeedMemberAsync(gym);
        var fourth = await SeedMemberAsync(gym);
        var running = await SeedMemberAsync(gym);
        await JoinChallengeAsync(gym, winner, ChallengeStatus.Ended, 2);
        await JoinChallengeAsync(gym, fourth, ChallengeStatus.Ended, 4);
        await JoinChallengeAsync(gym, running, ChallengeStatus.Active, null);

        foreach (var m in new[] { winner, fourth, running }) await CheckAsync(gym, m);

        Assert.Equal(["Challenger", "Podium"], await EarnedCodesAsync(gym, winner));
        Assert.Equal(["Challenger"], await EarnedCodesAsync(gym, fourth));
        Assert.Empty(await EarnedCodesAsync(gym, running));
    }

    /// <summary>GET /me/badges lists all 8 with progress; an earned badge shows its date and full progress, and the count matches.</summary>
    [Fact]
    public async Task My_badges_lists_all_eight_with_progress()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, streakWeeks: 2);
        await CheckInAsync(gym, member, Today);
        await CheckAsync(gym, member);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new GetMyBadgesQuery());

        Assert.True(result.IsSuccess);
        var badges = result.Value!;
        Assert.Equal(8, badges.Items.Count);
        Assert.Equal(1, badges.EarnedCount);
        var first = badges.Items.Single(b => b.Code == "FirstStep");
        Assert.True(first.IsEarned);
        Assert.NotNull(first.AwardedAt);
        var regular = badges.Items.Single(b => b.Code == "Regular");
        Assert.Equal((false, 2, 4), (regular.IsEarned, regular.ProgressCurrent, regular.ProgressTarget));
    }

    /// <summary>The job awards the badges that need no check-in (a streak, a finished challenge) and a second run awards nothing more.</summary>
    [Fact]
    public async Task Badge_job_awards_once()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, streakWeeks: 4);

        await using (var ctx = AsAnon())
            Assert.True((await ctx.Sender.Send(new RunPointsBadgeCheckCommand())).IsSuccess);
        await using (var ctx = AsAnon())
        {
            var again = await ctx.Sender.Send(new RunPointsBadgeCheckCommand());
            Assert.True(again.IsSuccess);
        }

        Assert.Equal(["Regular"], await EarnedCodesAsync(gym, member));
    }
}
