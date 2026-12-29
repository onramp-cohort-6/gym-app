using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetMemberProfile;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;
using Core.Test.Infrastructure;
using Xunit;
using ExperienceLevel = Core.Application.Features.Gyms.Contracts.ExperienceLevel;

namespace Core.Test;

/// <summary>M1.6-B another member's profile: public fields, level and badges only, active members of the same gym only.</summary>
[Collection("Integration")]
public sealed class MemberProfileOthersTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"prof-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<User> SeedPersonAsync(Guid gymId, MembershipStatus status = MembershipStatus.Active, bool withProfile = true)
    {
        var id = Guid.NewGuid();
        var membershipId = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"pf-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = "Lina", LastName = "Haddad", DateOfBirth = "01021990", Gender = Gender.Female, LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = membershipId, UserId = id, WorkspaceId = gymId, RoleId = GymRoles.MemberId, Status = status,
            IsActive = status == MembershipStatus.Active, JoinedAt = DateTimeOffset.UtcNow.AddDays(-5),
        });
        if (withProfile)
            db.MemberProfiles.Add(new MemberProfile
            {
                WorkspaceMembershipId = membershipId, WorkspaceId = gymId, MemberNumber = $"M-{Uid()}", Bio = "Morning lifter", Goals = "Squat 140",
                ExperienceLevel = Core.Domain.Gyms.ExperienceLevel.Advanced, LookingForPartner = true, PushEnabled = false,
                PreferredTimes = """[{"day":1,"from":"07:00","to":"08:30"}]""",
            });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Core.Application.Common.Result<MemberProfileDto>> ReadAsync(User caller, Guid gymId, Guid userId)
    {
        await using var ctx = As(caller.Id, caller.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new GetMemberProfileQuery(userId));
    }

    /// <summary>Another member sees the public fields, the level of their points row and their badges newest first, and nothing private.</summary>
    [Fact]
    public async Task A_member_sees_the_public_profile_level_and_badges()
    {
        var gym = await SeedGymAsync();
        var viewer = await SeedPersonAsync(gym.Id, withProfile: false);
        var target = await SeedPersonAsync(gym.Id);
        await using (var db = SeedDb())
        {
            db.MemberPoints.Add(new MemberPoints { WorkspaceId = gym.Id, UserId = target.Id, Balance = 700, LifetimePoints = 2100, LevelNumber = 3 });
            var badges = await db.Badges.OrderBy(b => b.Code).Take(2).ToListAsync();
            db.UserBadges.Add(new UserBadge { Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = target.Id, BadgeId = badges[0].Id, AwardedAt = DateTimeOffset.UtcNow.AddDays(-4) });
            db.UserBadges.Add(new UserBadge { Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = target.Id, BadgeId = badges[1].Id, AwardedAt = DateTimeOffset.UtcNow.AddDays(-1) });
            await db.SaveChangesAsync();
        }

        var result = await ReadAsync(viewer, gym.Id, target.Id);

        Assert.True(result.IsSuccess, result.Error.Code);
        var profile = result.Value!;
        Assert.Equal(("Lina Haddad", "Morning lifter", "Squat 140", ExperienceLevel.Advanced, true), (profile.DisplayName, profile.Bio, profile.Goals, profile.ExperienceLevel, profile.LookingForPartner));
        Assert.Equal(new PreferredTimeSlot(DayOfWeek.Monday, new TimeOnly(7, 0), new TimeOnly(8, 30)), Assert.Single(profile.PreferredTimes));
        Assert.Equal(PointsCatalog.Levels.Single(l => l.LevelNumber == 3).Name, profile.Level.Name);
        Assert.Equal(2, profile.Badges.Count);
        Assert.True(profile.Badges[0].AwardedAt > profile.Badges[1].AwardedAt);
        Assert.False(profile.IsPartner);
        Assert.Null(profile.ConversationId);

        var json = JsonSerializer.Serialize(profile);
        var memberNumber = await MemberNumberOfAsync(target.Id);
        foreach (var privateValue in new[] { "01021990", memberNumber, "Female", "700", "2100", target.Email!, "pushEnabled", "PushEnabled" })
            Assert.DoesNotContain(privateValue, json);
    }

    private async Task<string> MemberNumberOfAsync(Guid userId)
    {
        await using var db = SeedDb();
        return (await db.MemberProfiles.IgnoreQueryFilters().Where(p => p.WorkspaceMembership.UserId == userId).Select(p => p.MemberNumber).SingleAsync())!;
    }

    /// <summary>A member with no profile row reads empty fields and the first level, and a member can open their own profile.</summary>
    [Fact]
    public async Task A_member_without_a_profile_row_reads_defaults()
    {
        var gym = await SeedGymAsync();
        var viewer = await SeedPersonAsync(gym.Id);
        var bare = await SeedPersonAsync(gym.Id, withProfile: false);

        var profile = (await ReadAsync(viewer, gym.Id, bare.Id)).Value!;

        Assert.Equal((null, null, null, false, 1), (profile.Bio, profile.Goals, profile.ExperienceLevel, profile.LookingForPartner, profile.Level.Number));
        Assert.Empty(profile.PreferredTimes);
        Assert.Empty(profile.Badges);
        Assert.True((await ReadAsync(viewer, gym.Id, viewer.Id)).IsSuccess);
    }

    /// <summary>Another gym's person, a Pending or Left person and an unknown id are the same 404; a badge or level of another gym is not shown.</summary>
    [Fact]
    public async Task Only_active_members_of_this_gym_are_visible()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var viewer = await SeedPersonAsync(gym.Id);
        var outsider = await SeedPersonAsync(otherGym.Id);
        var pending = await SeedPersonAsync(gym.Id, MembershipStatus.Pending);
        var left = await SeedPersonAsync(gym.Id, MembershipStatus.Left);

        foreach (var id in new[] { outsider.Id, pending.Id, left.Id, Guid.NewGuid() })
            Assert.Equal("Member.NotFound", (await ReadAsync(viewer, gym.Id, id)).Error.Code);

        // A person who is in both gyms shows only this gym's level.
        var both = await SeedPersonAsync(gym.Id);
        await using (var db = SeedDb())
        {
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = both.Id, WorkspaceId = otherGym.Id, RoleId = GymRoles.MemberId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            db.MemberPoints.Add(new MemberPoints { WorkspaceId = otherGym.Id, UserId = both.Id, LifetimePoints = 9000, LevelNumber = 6 });
            await db.SaveChangesAsync();
        }
        Assert.Equal(1, (await ReadAsync(viewer, gym.Id, both.Id)).Value!.Level.Number);
    }

    /// <summary>A person who is not yet a member (Pending) cannot read profiles.</summary>
    [Fact]
    public async Task A_pending_person_cannot_read_profiles()
    {
        var gym = await SeedGymAsync();
        var target = await SeedPersonAsync(gym.Id);
        var pending = await SeedPersonAsync(gym.Id, MembershipStatus.Pending);

        Assert.False((await ReadAsync(pending, gym.Id, target.Id)).IsSuccess);
    }
}
