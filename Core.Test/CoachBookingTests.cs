using Core.Application.Features.Ai.Coach;
using Core.Application.Features.Ai.Contracts;
using Core.Domain.Ai;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
using BookingStatus = Core.Domain.Bookings.BookingStatus;
using ServiceKind = Core.Domain.Bookings.ServiceKind;
using ContractBookingStatus = Core.Application.Features.Booking.Contracts.BookingStatus;

namespace Core.Test;

/// <summary>M11.9-B accepting, declining and booking an AI coach plan, on the real database.</summary>
[Collection("Integration")]
public sealed class CoachBookingTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private sealed record Seeded(Workspace Gym, User Member, Service Yoga, Service Pt, Session YogaSession, Session PtSession, Session FullSession, Guid PlanId, Guid[] ItemIds);

    private async Task<User> SeedMemberAsync(Guid gymId, string first)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"cb-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = first, LastName = "Test", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = GymRoles.MemberId, Status = MembershipStatus.Active,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow.AddDays(-1),
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Service> SeedServiceAsync(Guid gymId, string name, ServiceKind kind)
    {
        var service = new Service
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, Name = name, Kind = kind, DurationMinutes = 60,
            DefaultCapacity = kind == ServiceKind.Class ? 10 : 1, RequiresApproval = kind == ServiceKind.Personal, IsActive = true,
        };
        await using var db = SeedDb();
        db.Services.Add(service);
        await db.SaveChangesAsync();
        return service;
    }

    private async Task<Session> SeedSessionAsync(Guid gymId, Guid serviceId, int daysAhead, int capacity = 10)
    {
        var start = new DateTimeOffset(DateTimeOffset.UtcNow.UtcDateTime.Date, TimeSpan.Zero).AddDays(daysAhead).AddHours(17);
        var session = new Session
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, ServiceId = serviceId, StartsAt = start, EndsAt = start.AddHours(1),
            Capacity = capacity, Status = SessionStatus.Scheduled,
        };
        await using var db = SeedDb();
        db.Sessions.Add(session);
        await db.SaveChangesAsync();
        return session;
    }

    /// <summary>A gym, a member and a Draft plan with three items: a class, a personal training (needs approval) and a full session.</summary>
    private async Task<Seeded> SeedAsync(CoachPlanState state = CoachPlanState.Draft)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"cb-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(gym);
            await db.SaveChangesAsync();
        }

        var member = await SeedMemberAsync(gym.Id, "Mia");
        var other = await SeedMemberAsync(gym.Id, "Other");
        var yoga = await SeedServiceAsync(gym.Id, "Yoga flow", ServiceKind.Class);
        var pt = await SeedServiceAsync(gym.Id, "Personal training", ServiceKind.Personal);
        var yogaSession = await SeedSessionAsync(gym.Id, yoga.Id, 2);
        var ptSession = await SeedSessionAsync(gym.Id, pt.Id, 3, capacity: 1);
        var full = await SeedSessionAsync(gym.Id, yoga.Id, 1, capacity: 1);

        var plan = new CoachPlan { Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = member.Id, Goal = "Get stronger", Summary = "A week.", Status = state };
        var items = new[] { (yoga, yogaSession), (pt, ptSession), (yoga, full) }
            .Select((x, i) => new CoachPlanItem
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, PlanId = plan.Id, SortOrder = i, ServiceId = x.Item1.Id, SessionId = x.Item2.Id, Note = "n",
            }).ToArray();
        await using (var db = SeedDb())
        {
            db.CoachPlans.Add(plan);
            db.CoachPlanItems.AddRange(items);
            db.Bookings.Add(new Booking { Id = Guid.NewGuid(), WorkspaceId = gym.Id, SessionId = full.Id, MemberUserId = other.Id, Status = BookingStatus.Approved });
            await db.SaveChangesAsync();
        }

        return new Seeded(gym, member, yoga, pt, yogaSession, ptSession, full, plan.Id, items.Select(i => i.Id).ToArray());
    }

    /// <summary>Accept and decline move only a draft, only once, and only my own plan; a plan is never booked before it is accepted.</summary>
    [Fact]
    public async Task Accept_and_decline_move_a_draft_once_and_booking_needs_an_accepted_plan()
    {
        var s = await SeedAsync();
        await using var ctx = As(s.Member.Id, s.Member.Email!, workspaceId: s.Gym.Id);

        var early = await ctx.Sender.Send(new CreateCoachBookingsCommand(s.PlanId, new CreateCoachBookingsRequest([s.ItemIds[0]])));
        Assert.Equal("Coach.PlanNotAccepted", early.Error.Code);

        var accepted = await ctx.Sender.Send(new AcceptCoachPlanCommand(s.PlanId));
        Assert.True(accepted.IsSuccess, accepted.Error.Code);
        Assert.Equal(CoachPlanStatus.Accepted, accepted.Value!.Status);
        Assert.Equal("Coach.PlanNotDraft", (await ctx.Sender.Send(new AcceptCoachPlanCommand(s.PlanId))).Error.Code);
        Assert.Equal("Coach.PlanNotDraft", (await ctx.Sender.Send(new DeclineCoachPlanCommand(s.PlanId))).Error.Code);
        Assert.Equal("Coach.PlanNotFound", (await ctx.Sender.Send(new AcceptCoachPlanCommand(Guid.NewGuid()))).Error.Code);

        var declined = await SeedAsync();
        await using var ctx2 = As(declined.Member.Id, declined.Member.Email!, workspaceId: declined.Gym.Id);
        var result = await ctx2.Sender.Send(new DeclineCoachPlanCommand(declined.PlanId));
        Assert.Equal(CoachPlanStatus.Declined, result.Value!.Status);
        Assert.Equal("Coach.PlanNotAccepted", (await ctx2.Sender.Send(new CreateCoachBookingsCommand(
            declined.PlanId, new CreateCoachBookingsRequest([declined.ItemIds[0]])))).Error.Code);
    }

    /// <summary>Someone else's plan is the same 404 as a missing one, for all three routes.</summary>
    [Fact]
    public async Task Another_members_plan_is_not_found()
    {
        var s = await SeedAsync();
        var intruder = await SeedMemberAsync(s.Gym.Id, "Intruder");
        await using var ctx = As(intruder.Id, intruder.Email!, workspaceId: s.Gym.Id);

        Assert.Equal("Coach.PlanNotFound", (await ctx.Sender.Send(new AcceptCoachPlanCommand(s.PlanId))).Error.Code);
        Assert.Equal("Coach.PlanNotFound", (await ctx.Sender.Send(new DeclineCoachPlanCommand(s.PlanId))).Error.Code);
        Assert.Equal("Coach.PlanNotFound", (await ctx.Sender.Send(new CreateCoachBookingsCommand(
            s.PlanId, new CreateCoachBookingsRequest([s.ItemIds[0]])))).Error.Code);
    }

    /// <summary>
    /// Each item follows its service's approval rule (a class is Approved, personal training Requested), is stored with source
    /// AiCoach and linked to its item; a full session and an unknown item fail on their own; a repeat books nothing twice.
    /// </summary>
    [Fact]
    public async Task Booking_follows_each_services_approval_rule_and_one_failure_does_not_stop_the_rest()
    {
        var s = await SeedAsync(CoachPlanState.Accepted);
        var unknown = Guid.NewGuid();
        await using var ctx = As(s.Member.Id, s.Member.Email!, workspaceId: s.Gym.Id);

        var result = await ctx.Sender.Send(new CreateCoachBookingsCommand(
            s.PlanId, new CreateCoachBookingsRequest([s.ItemIds[0], s.ItemIds[1], s.ItemIds[2], unknown, s.ItemIds[0]])));

        Assert.True(result.IsSuccess, result.Error.Code);
        var r = result.Value!.Results;
        Assert.Equal([s.ItemIds[0], s.ItemIds[1], s.ItemIds[2], unknown], r.Select(x => x.ItemId));
        Assert.Equal((ContractBookingStatus.Approved, (string?)null), (r[0].BookingStatus!.Value, r[0].ErrorCode));
        Assert.Equal((ContractBookingStatus.Requested, (string?)null), (r[1].BookingStatus!.Value, r[1].ErrorCode));
        Assert.Equal(("Booking.SessionFull", (Guid?)null), (r[2].ErrorCode, r[2].BookingId));
        Assert.Equal("Coach.ItemNotFound", r[3].ErrorCode);

        await using (var db = SeedDb())
        {
            var bookings = await db.Bookings.IgnoreQueryFilters().Where(b => b.MemberUserId == s.Member.Id).ToListAsync();
            Assert.Equal(2, bookings.Count);
            Assert.All(bookings, b => Assert.Equal(BookingSource.AiCoach, b.Source));
            var linked = await db.CoachPlanItems.IgnoreQueryFilters().Where(i => i.PlanId == s.PlanId && i.BookingId != null).Select(i => i.BookingId).ToListAsync();
            Assert.Equal(bookings.Select(b => (Guid?)b.Id).Order(), linked.Order());
        }

        var again = await ctx.Sender.Send(new CreateCoachBookingsCommand(s.PlanId, new CreateCoachBookingsRequest([s.ItemIds[0], s.ItemIds[1]])));
        Assert.Equal([r[0].BookingId, r[1].BookingId], again.Value!.Results.Select(x => x.BookingId));
        await using var db2 = SeedDb();
        Assert.Equal(2, await db2.Bookings.IgnoreQueryFilters().CountAsync(b => b.MemberUserId == s.Member.Id));
    }

    /// <summary>An empty list is refused before anything is booked.</summary>
    [Fact]
    public async Task An_empty_item_list_is_refused()
    {
        var s = await SeedAsync(CoachPlanState.Accepted);
        await using var ctx = As(s.Member.Id, s.Member.Email!, workspaceId: s.Gym.Id);
        var result = await ctx.Sender.Send(new CreateCoachBookingsCommand(s.PlanId, new CreateCoachBookingsRequest([])));
        Assert.Equal("Validation.Failed", result.Error.Code);
    }
}
