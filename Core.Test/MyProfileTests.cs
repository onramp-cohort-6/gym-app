using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.MyProfile.GetMyInviteCode;
using Core.Application.Features.Gyms.MyProfile.GetMyMemberProfile;
using Core.Application.Features.Gyms.MyProfile.UpdateMyMemberProfile;
using Core.Application.Features.Gyms.MyProfile.UpdateMyPreferences;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;
using ExperienceLevel = Core.Application.Features.Gyms.Contracts.ExperienceLevel;

namespace Core.Test;

/// <summary>The caller's own profile, preferences and invite code in the session gym (M1.5-B).</summary>
[Collection("Integration")]
public sealed class MyProfileTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<Workspace> SeedGymAsync(WorkspaceKind kind = WorkspaceKind.Managed)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = "Asia/Beirut", Kind = kind };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<User> SeedMemberAsync(params Workspace[] gyms)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"u-{Uid()}@test.local", PasswordHash = "x", IsActive = true, FirstName = "Sam", LastName = "Stone",
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        foreach (var gym in gyms)
        {
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = UserRoleId,
                IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
        }

        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>Every member profile row of one user, read past the tenancy filter.</summary>
    private async Task<List<MemberProfile>> ProfilesOfAsync(Guid userId)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        using var bypass = scope.Bypass("test verification");
        await using var db = new CoreDbContext(
            new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);
        return await db.MemberProfiles.AsNoTracking()
            .Where(p => p.WorkspaceMembership.UserId == userId)
            .ToListAsync();
    }

    private static UpdateMyMemberProfileCommand FullUpdate() => new(
        " Nour ", "Haddad", "Early riser", "Run 10K", ExperienceLevel.Intermediate,
        [new PreferredTimeSlot(DayOfWeek.Monday, new TimeOnly(7, 0), new TimeOnly(8, 30))],
        new DateOnly(1996, 3, 14), Gender.Female);

    /// <summary>A member with no profile row reads the defaults, and reading creates nothing.</summary>
    [Fact]
    public async Task Reading_without_a_row_gives_defaults_and_writes_nothing()
    {
        var gym = await SeedGymAsync();
        var user = await SeedMemberAsync(gym);

        await using var ctx = As(user.Id, user.Email!, workspaceId: gym.Id);
        var profile = (await ctx.Sender.Send(new GetMyMemberProfileQuery())).Value!;

        Assert.Equal("Sam Stone", profile.DisplayName);
        Assert.Null(profile.MemberNumber);
        Assert.Null(profile.Bio);
        Assert.Empty(profile.PreferredTimes);
        Assert.Equal("Rookie", profile.LevelName);
        Assert.False(profile.LookingForPartner);
        Assert.True(profile.ShowOnLeaderboard);
        Assert.True(profile.PushEnabled);
        Assert.True(profile.InAppEnabled);
        Assert.Empty(await ProfilesOfAsync(user.Id));
    }

    /// <summary>A saved profile reads back the same in a new request, and a cleared field stays cleared.</summary>
    [Fact]
    public async Task Profile_changes_persist_and_can_be_cleared()
    {
        var gym = await SeedGymAsync();
        var user = await SeedMemberAsync(gym);

        await using (var ctx = As(user.Id, user.Email!, workspaceId: gym.Id))
            Assert.True((await ctx.Sender.Send(FullUpdate())).IsSuccess);

        await using (var ctx = As(user.Id, user.Email!, workspaceId: gym.Id))
        {
            var profile = (await ctx.Sender.Send(new GetMyMemberProfileQuery())).Value!;
            Assert.Equal("Nour", profile.FirstName);
            Assert.Equal("Early riser", profile.Bio);
            Assert.Equal("Run 10K", profile.Goals);
            Assert.Equal(ExperienceLevel.Intermediate, profile.ExperienceLevel);
            Assert.Equal(new TimeOnly(8, 30), Assert.Single(profile.PreferredTimes).To);
            Assert.Equal(new DateOnly(1996, 3, 14), profile.DateOfBirth);
            Assert.Equal(Gender.Female, profile.Gender);
        }

        await using (var ctx = As(user.Id, user.Email!, workspaceId: gym.Id))
        {
            var cleared = (await ctx.Sender.Send(FullUpdate() with { Bio = " ", PreferredTimes = null, DateOfBirth = null })).Value!;
            Assert.Null(cleared.Bio);
            Assert.Empty(cleared.PreferredTimes);
            Assert.Null(cleared.DateOfBirth);
        }
    }

    /// <summary>A date the website stored as yyyy-MM-dd is read, and stays as it is while the date does not change.</summary>
    [Fact]
    public async Task Website_date_of_birth_is_read_and_kept()
    {
        var gym = await SeedGymAsync();
        var user = await SeedMemberAsync(gym);
        await using (var db = SeedDb())
            await db.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.DateOfBirth, "1996-03-14"));

        await using var ctx = As(user.Id, user.Email!, workspaceId: gym.Id);
        var profile = (await ctx.Sender.Send(FullUpdate())).Value!;

        Assert.Equal(new DateOnly(1996, 3, 14), profile.DateOfBirth);
        await using var verify = SeedDb();
        Assert.Equal("1996-03-14", (await verify.Users.SingleAsync(u => u.Id == user.Id)).DateOfBirth);
    }

    /// <summary>
    /// The leaderboard opt-out and the push and in-app switches are stored, and an omitted switch stays unchanged.
    /// </summary>
    [Fact]
    public async Task Preferences_persist_and_omitted_fields_stay()
    {
        var gym = await SeedGymAsync();
        var user = await SeedMemberAsync(gym);

        await using (var ctx = As(user.Id, user.Email!, workspaceId: gym.Id))
            await ctx.Sender.Send(new UpdateMyPreferencesCommand(LookingForPartner: true, ShowOnLeaderboard: null, null, null));

        await using (var ctx = As(user.Id, user.Email!, workspaceId: gym.Id))
        {
            var result = (await ctx.Sender.Send(new UpdateMyPreferencesCommand(null, ShowOnLeaderboard: false, false, false))).Value!;
            Assert.Equal(new PreferencesDto(true, false, false, false), result);
        }

        var stored = Assert.Single(await ProfilesOfAsync(user.Id));
        Assert.False(stored.ShowOnLeaderboard);
        Assert.False(stored.PushEnabled);
        Assert.False(stored.InAppEnabled);
    }

    /// <summary>Each gym has its own profile: what is saved in one gym is not seen in the other.</summary>
    [Fact]
    public async Task Another_gym_has_its_own_profile()
    {
        var gymA = await SeedGymAsync();
        var gymB = await SeedGymAsync();
        var user = await SeedMemberAsync(gymA, gymB);

        string codeA;
        await using (var ctx = As(user.Id, user.Email!, workspaceId: gymA.Id))
        {
            await ctx.Sender.Send(FullUpdate());
            codeA = (await ctx.Sender.Send(new GetMyInviteCodeCommand())).Value!.InviteCode;
        }

        await using var other = As(user.Id, user.Email!, workspaceId: gymB.Id);
        var profileB = (await other.Sender.Send(new GetMyMemberProfileQuery())).Value!;
        var codeB = (await other.Sender.Send(new GetMyInviteCodeCommand())).Value!.InviteCode;

        Assert.Null(profileB.Bio);
        Assert.NotEqual(codeA, codeB);
        // The name belongs to the user, so it is the same everywhere.
        Assert.Equal("Nour", profileB.FirstName);
    }

    /// <summary>The invite code is made once, and requests arriving together all get that one code.</summary>
    [Fact]
    public async Task Invite_code_is_stable_even_when_requests_race()
    {
        var gym = await SeedGymAsync();
        var user = await SeedMemberAsync(gym);

        var codes = await Task.WhenAll(Enumerable.Range(0, 6).Select(async _ =>
        {
            await using var ctx = As(user.Id, user.Email!, workspaceId: gym.Id);
            return (await ctx.Sender.Send(new GetMyInviteCodeCommand())).Value!.InviteCode;
        }));

        Assert.Single(codes.Distinct());
        Assert.Equal(MemberProfile.InviteCodeLength, codes[0].Length);
        Assert.Equal(codes[0], Assert.Single(await ProfilesOfAsync(user.Id)).InviteCode);
    }

    /// <summary>A Personal workspace is not a gym: all four routes answer 404 and nothing is written.</summary>
    [Fact]
    public async Task Personal_workspace_is_refused()
    {
        var personal = await SeedGymAsync(WorkspaceKind.Personal);
        var user = await SeedMemberAsync(personal);

        await using var ctx = As(user.Id, user.Email!, workspaceId: personal.Id);

        Assert.Equal("Gym.NotFound", (await ctx.Sender.Send(new GetMyMemberProfileQuery())).Error.Code);
        Assert.Equal("Gym.NotFound", (await ctx.Sender.Send(FullUpdate())).Error.Code);
        Assert.Equal("Gym.NotFound", (await ctx.Sender.Send(new UpdateMyPreferencesCommand(true, null, null, null))).Error.Code);
        Assert.Equal("Gym.NotFound", (await ctx.Sender.Send(new GetMyInviteCodeCommand())).Error.Code);
        Assert.Empty(await ProfilesOfAsync(user.Id));
    }

    /// <summary>A support session is not a member of the gym, and a caller without a token is unauthorized.</summary>
    [Fact]
    public async Task Support_session_and_anonymous_are_refused()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync();
        await using (var db = SeedDb())
            await db.Users.Where(u => u.Id == admin.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsPlatformAdmin, true));

        await using (var support = AsSupportSession(admin.Id, admin.Email!, gym.Id, AdminRoleId))
            Assert.Equal("Member.NotFound", (await support.Sender.Send(new GetMyInviteCodeCommand())).Error.Code);

        await using var anon = AsAnon();
        Assert.False((await anon.Sender.Send(new GetMyMemberProfileQuery())).IsSuccess);
    }
}
