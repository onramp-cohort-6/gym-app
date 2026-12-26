using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Commands.AddCoachTimeOff;
using Core.Application.Features.Booking.Commands.RemoveCoachTimeOff;
using Core.Application.Features.Booking.Commands.ReplaceCoachAvailability;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Booking.Queries.GetCoachAvailability;
using Core.Application.Features.Booking.Queries.GetCoaches;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>Coaches, their weekly hours and time off: who may manage them, gym isolation, errors and the feature switch.</summary>
[Collection("Integration")]
public sealed class CoachAvailabilityTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private readonly string _connectionString = pg.ConnectionString;

    private static readonly DateTimeOffset June = new(2026, 6, 15, 0, 0, 0, TimeSpan.Zero);

    private async Task<Guid> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym.Id;
    }

    private async Task<User> SeedMemberAsync(Guid gymId, Guid roleId, bool active = true)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"u-{Uid()}@test.local", PasswordHash = "x", IsActive = true, FirstName = "Sam", LastName = Uid(),
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = roleId, IsActive = active,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private TestContext In(Guid gymId, User user) => As(user.Id, user.Email!, workspaceId: gymId);

    private static AvailabilitySlotDto Slot(DayOfWeek day, int from, int to) => new(day, new TimeOnly(from, 0), new TimeOnly(to, 0));

    /// <summary>A coach saves hours and time off and reads them back; a second save replaces the whole set.</summary>
    [Fact]
    public async Task Coach_manages_own_hours_and_time_off()
    {
        var gym = await SeedGymAsync();
        var coach = await SeedMemberAsync(gym, GymRoles.CoachId);
        await using var ctx = In(gym, coach);

        Assert.True((await ctx.Sender.Send(new ReplaceCoachAvailabilityCommand(coach.Id, [Slot(DayOfWeek.Friday, 9, 12)]))).IsSuccess);
        Assert.True((await ctx.Sender.Send(new ReplaceCoachAvailabilityCommand(
            coach.Id, [Slot(DayOfWeek.Sunday, 9, 12), Slot(DayOfWeek.Monday, 12, 14), Slot(DayOfWeek.Monday, 9, 12)]))).IsSuccess);
        var added = await ctx.Sender.Send(new AddCoachTimeOffCommand(coach.Id, June, June.AddDays(1), " Holiday "));

        var read = await ctx.Sender.Send(new GetCoachAvailabilityQuery(coach.Id));
        Assert.Equal(
            [Slot(DayOfWeek.Monday, 9, 12), Slot(DayOfWeek.Monday, 12, 14), Slot(DayOfWeek.Sunday, 9, 12)], read.Value!.Weekly);
        var timeOff = Assert.Single(read.Value.TimeOff);
        Assert.Equal(added.Value!.Id, timeOff.Id);
        Assert.Equal("Holiday", timeOff.Reason);

        Assert.True((await ctx.Sender.Send(new RemoveCoachTimeOffCommand(coach.Id, timeOff.Id))).IsSuccess);
        Assert.Empty((await ctx.Sender.Send(new GetCoachAvailabilityQuery(coach.Id))).Value!.TimeOff);
    }

    /// <summary>A manager (services.manage) edits any coach and lists only active coaches of the gym.</summary>
    [Fact]
    public async Task Manager_edits_any_coach_and_list_holds_only_active_coaches()
    {
        var gym = await SeedGymAsync();
        var manager = await SeedMemberAsync(gym, GymRoles.ManagerId);
        var coach = await SeedMemberAsync(gym, GymRoles.CoachId);
        await SeedMemberAsync(gym, GymRoles.CoachId, active: false);
        await SeedMemberAsync(gym, GymRoles.MemberId);
        await using var ctx = In(gym, manager);

        Assert.True((await ctx.Sender.Send(new ReplaceCoachAvailabilityCommand(coach.Id, [Slot(DayOfWeek.Monday, 9, 12)]))).IsSuccess);
        var list = await ctx.Sender.Send(new GetCoachesQuery());

        Assert.Equal(coach.Id, Assert.Single(list.Value!.Items).UserId);
    }

    /// <summary>A coach cannot touch another coach, and a member can do nothing: 403 Availability.NotAllowed.</summary>
    [Fact]
    public async Task Wrong_role_is_refused()
    {
        var gym = await SeedGymAsync();
        var coach = await SeedMemberAsync(gym, GymRoles.CoachId);
        var other = await SeedMemberAsync(gym, GymRoles.CoachId);
        var member = await SeedMemberAsync(gym, GymRoles.MemberId);

        await using (var ctx = In(gym, coach))
        {
            var read = await ctx.Sender.Send(new GetCoachAvailabilityQuery(other.Id));
            var write = await ctx.Sender.Send(new ReplaceCoachAvailabilityCommand(other.Id, []));
            var add = await ctx.Sender.Send(new AddCoachTimeOffCommand(other.Id, June, June.AddDays(1), null));
            var remove = await ctx.Sender.Send(new RemoveCoachTimeOffCommand(other.Id, Guid.NewGuid()));

            Assert.All(new[] { read.Error.Code, write.Error.Code, add.Error.Code, remove.Error.Code },
                code => Assert.Equal("Availability.NotAllowed", code));
        }

        await using var asMember = In(gym, member);
        Assert.Equal("Availability.NotAllowed", (await asMember.Sender.Send(new GetCoachesQuery())).Error.Code);
        Assert.Equal("Availability.NotAllowed", (await asMember.Sender.Send(new GetCoachAvailabilityQuery(member.Id))).Error.Code);
    }

    /// <summary>A coach of another gym, a non-coach and a stranger are all 404 Member.NotFound.</summary>
    [Fact]
    public async Task Not_a_coach_of_this_gym_is_not_found()
    {
        var gymA = await SeedGymAsync();
        var gymB = await SeedGymAsync();
        var manager = await SeedMemberAsync(gymA, GymRoles.ManagerId);
        var member = await SeedMemberAsync(gymA, GymRoles.MemberId);
        var elsewhere = await SeedMemberAsync(gymB, GymRoles.CoachId);
        await using var ctx = In(gymA, manager);

        foreach (var id in new[] { elsewhere.Id, member.Id, Guid.NewGuid() })
        {
            Assert.Equal("Member.NotFound", (await ctx.Sender.Send(new GetCoachAvailabilityQuery(id))).Error.Code);
            Assert.Equal("Member.NotFound", (await ctx.Sender.Send(new ReplaceCoachAvailabilityCommand(id, []))).Error.Code);
        }
    }

    /// <summary>One person coaching in two gyms: gym A sees none of gym B's hours, and B's time-off id is 404 in A.</summary>
    [Fact]
    public async Task Other_gym_rows_are_invisible()
    {
        var gymA = await SeedGymAsync();
        var gymB = await SeedGymAsync();
        var coach = await SeedMemberAsync(gymB, GymRoles.CoachId);
        await using (var db = SeedDb())
        {
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = coach.Id, WorkspaceId = gymA, RoleId = GymRoles.CoachId, IsActive = true,
            });
            await db.SaveChangesAsync();
        }

        Guid timeOffInB;
        await using (var inB = In(gymB, coach))
        {
            await inB.Sender.Send(new ReplaceCoachAvailabilityCommand(coach.Id, [Slot(DayOfWeek.Monday, 9, 12)]));
            timeOffInB = (await inB.Sender.Send(new AddCoachTimeOffCommand(coach.Id, June, June.AddDays(1), null))).Value!.Id;
        }

        await using var inA = In(gymA, coach);
        var read = await inA.Sender.Send(new GetCoachAvailabilityQuery(coach.Id));
        Assert.Empty(read.Value!.Weekly);
        Assert.Empty(read.Value.TimeOff);
        Assert.Equal("TimeOff.NotFound", (await inA.Sender.Send(new RemoveCoachTimeOffCommand(coach.Id, timeOffInB))).Error.Code);
        await inA.Sender.Send(new ReplaceCoachAvailabilityCommand(coach.Id, []));

        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        using var release = scope.Bypass("test check");
        await using var verify = new CoreDbContext(
            new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(_connectionString).Options, scope);
        Assert.Single(await verify.CoachAvailability.Where(a => a.CoachUserId == coach.Id).ToListAsync());
    }

    /// <summary>Bad ranges and overlapping blocks are refused and leave the saved hours as they were.</summary>
    [Fact]
    public async Task Invalid_input_is_refused_and_changes_nothing()
    {
        var gym = await SeedGymAsync();
        var coach = await SeedMemberAsync(gym, GymRoles.CoachId);
        await using var ctx = In(gym, coach);
        await ctx.Sender.Send(new ReplaceCoachAvailabilityCommand(coach.Id, [Slot(DayOfWeek.Monday, 9, 12)]));

        var range = await ctx.Sender.Send(new ReplaceCoachAvailabilityCommand(coach.Id, [Slot(DayOfWeek.Monday, 12, 12)]));
        var overlap = await ctx.Sender.Send(new ReplaceCoachAvailabilityCommand(
            coach.Id, [Slot(DayOfWeek.Tuesday, 9, 12), Slot(DayOfWeek.Tuesday, 11, 13)]));
        var timeOff = await ctx.Sender.Send(new AddCoachTimeOffCommand(coach.Id, June, June, null));

        Assert.Equal("Availability.InvalidRange", range.Error.Code);
        Assert.Equal("Availability.Overlap", overlap.Error.Code);
        Assert.Equal("TimeOff.InvalidRange", timeOff.Error.Code);
        var read = await ctx.Sender.Send(new GetCoachAvailabilityQuery(coach.Id));
        Assert.Equal([Slot(DayOfWeek.Monday, 9, 12)], read.Value!.Weekly);
        Assert.Empty(read.Value.TimeOff);
    }

    /// <summary>With gym.services off every route answers Feature.Disabled.</summary>
    [Fact]
    public async Task Feature_off_refuses_every_request()
    {
        var gym = await SeedGymAsync();
        var coach = await SeedMemberAsync(gym, GymRoles.CoachId);
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymServices, false);
        try
        {
            await using var ctx = In(gym, coach);
            var codes = new[]
            {
                (await ctx.Sender.Send(new GetCoachesQuery())).Error.Code,
                (await ctx.Sender.Send(new GetCoachAvailabilityQuery(coach.Id))).Error.Code,
                (await ctx.Sender.Send(new ReplaceCoachAvailabilityCommand(coach.Id, []))).Error.Code,
                (await ctx.Sender.Send(new AddCoachTimeOffCommand(coach.Id, June, June.AddDays(1), null))).Error.Code,
                (await ctx.Sender.Send(new RemoveCoachTimeOffCommand(coach.Id, Guid.NewGuid()))).Error.Code,
            };

            Assert.All(codes, code => Assert.Equal("Feature.Disabled", code));
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }
}
