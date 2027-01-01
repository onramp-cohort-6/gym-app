using System.Text.Json;
using Core.Application.Common;
using Core.Application.Features.Ai.Chat;
using Core.Application.Features.Ai.Coach;
using Core.Application.Features.Ai.Contracts;
using Contract = Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Ai;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>M11.8-B the AI coach plan with tool calls, on the real database with a fake chat model.</summary>
[Collection("Integration")]
public sealed class CoachPlanTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private sealed record Gym(Workspace Workspace, User Member, Service Yoga, Service Pt, Session YogaSession, Session PtSession, Session FullSession);

    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"cp-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<User> SeedMemberAsync(Guid gymId, string first = "Mia", string? goals = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"cp-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = first, LastName = "Test", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        var membership = new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = GymRoles.MemberId, Status = MembershipStatus.Active,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow.AddDays(-1),
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(membership);
        db.MemberProfiles.Add(new MemberProfile
        {
            WorkspaceMembershipId = membership.Id, WorkspaceId = gymId, Goals = goals, ExperienceLevel = Core.Domain.Gyms.ExperienceLevel.Beginner,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Service> SeedServiceAsync(Guid gymId, string name, ServiceKind kind, bool active = true, decimal? price = null)
    {
        var service = new Service
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, Name = name, Kind = kind, DurationMinutes = 60,
            DefaultCapacity = kind == ServiceKind.Class ? 10 : 1, RequiresApproval = kind == ServiceKind.Personal, IsActive = active, Price = price,
        };
        await using var db = SeedDb();
        db.Services.Add(service);
        await db.SaveChangesAsync();
        return service;
    }

    private async Task<Session> SeedSessionAsync(Guid gymId, Guid serviceId, int daysAhead, int capacity = 10, Guid? coachId = null)
    {
        var start = new DateTimeOffset(DateTimeOffset.UtcNow.UtcDateTime.Date, TimeSpan.Zero).AddDays(daysAhead).AddHours(17);
        var session = new Session
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, ServiceId = serviceId, CoachUserId = coachId, StartsAt = start,
            EndsAt = start.AddHours(1), Capacity = capacity, Status = SessionStatus.Scheduled,
        };
        await using var db = SeedDb();
        db.Sessions.Add(session);
        await db.SaveChangesAsync();
        return session;
    }

    private async Task<Gym> SeedAsync()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id, goals: "get stronger");
        var coach = await SeedMemberAsync(gym.Id, "Coach");
        var yoga = await SeedServiceAsync(gym.Id, "Yoga flow", ServiceKind.Class);
        var pt = await SeedServiceAsync(gym.Id, "Personal training", ServiceKind.Personal, price: 40);
        var yogaSession = await SeedSessionAsync(gym.Id, yoga.Id, 2, coachId: coach.Id);
        var ptSession = await SeedSessionAsync(gym.Id, pt.Id, 3, capacity: 1, coachId: coach.Id);
        // A full session: its one place is held by another member's approved booking.
        var other = await SeedMemberAsync(gym.Id, "Other");
        var full = await SeedSessionAsync(gym.Id, yoga.Id, 1, capacity: 1);
        await using (var db = SeedDb())
        {
            db.Bookings.Add(new Booking { Id = Guid.NewGuid(), WorkspaceId = gym.Id, SessionId = full.Id, MemberUserId = other.Id, Status = BookingStatus.Approved });
            await db.SaveChangesAsync();
        }

        return new Gym(gym, member, yoga, pt, yogaSession, ptSession, full);
    }

    private static CreateCoachPlanRequest Request(string goal = "Build strength for the summer") => new(
        goal, Contract.ExperienceLevel.Beginner,
        [new PreferredTimeSlot(DayOfWeek.Monday, new TimeOnly(17, 0), new TimeOnly(19, 0))], "No jumping please");

    private static ChatToolCall Call(string id, string name, string args = "{}") => new(id, name, args);

    /// <summary>The scripted model: round 1 asks for services and sessions, round 2 answers with the plan built by <paramref name="answer"/> from what the tools returned.</summary>
    private static Func<ChatRequest, int, ChatResponse> TwoRounds(Func<JsonElement, string> answer) => (request, call) =>
    {
        if (call == 1)
            return ChatResponse.Calls([Call("a", CoachPlanning.ListServices), Call("b", CoachPlanning.ListSessions)], 200, 20, 0.001m);

        var sessions = JsonDocument.Parse(request.Messages.Last(m => m.ToolCallId == "b").Content!).RootElement;
        return ChatResponse.Text(answer(sessions), 300, 80, 0.002m);
    };

    private static string Plan(params (Guid Session, string Note)[] picks) => JsonSerializer.Serialize(new
    {
        summary = "Two sessions that build strength.",
        items = picks.Select(p => new { sessionId = p.Session, note = p.Note }),
    });

    /// <summary>The plan holds only this gym's sessions the tools showed: other gyms, inactive services and full sessions never reach the model; usage is summed.</summary>
    [Fact]
    public async Task Plan_is_built_from_this_gyms_tool_results_only()
    {
        var g = await SeedAsync();
        var otherGym = await SeedGymAsync();
        var foreign = await SeedServiceAsync(otherGym.Id, "Foreign boxing", ServiceKind.Class);
        await SeedSessionAsync(otherGym.Id, foreign.Id, 2);
        var retired = await SeedServiceAsync(g.Workspace.Id, "Retired spin", ServiceKind.Class, active: false);
        await SeedSessionAsync(g.Workspace.Id, retired.Id, 2);

        await using var ctx = As(g.Member.Id, g.Member.Email!, workspaceId: g.Workspace.Id);
        var chat = ctx.Get<FakeChatModelClient>();
        chat.Respond = TwoRounds(_ => Plan((g.YogaSession.Id, "A gentle start."), (g.PtSession.Id, "One to one help.")));

        var result = await ctx.Sender.Send(new CreateCoachPlanCommand(Request()));

        Assert.True(result.IsSuccess, result.Error.Code);
        var plan = result.Value!;
        Assert.Equal((CoachPlanStatus.Draft, "Build strength for the summer", CoachPlanning.Disclaimer), (plan.Status, plan.Goal, plan.Disclaimer));
        Assert.Equal([g.YogaSession.Id, g.PtSession.Id], plan.Items.Select(i => i.SessionId));
        var pt = plan.Items[1];
        Assert.Equal((g.Pt.Id, "Personal training", "One to one help.", 40m, true), (pt.ServiceId, pt.Title, pt.Note, pt.Price, pt.RequiresApproval));
        Assert.Equal(g.PtSession.StartsAt, pt.StartsAt);
        Assert.Equal("Coach Test", pt.CoachName);

        // What the model saw: this gym's active services and open sessions, nothing else.
        var shown = string.Join(' ', chat.Calls[1].Messages.Where(m => m.Role == ChatRole.Tool).Select(m => m.Content));
        Assert.Contains("Yoga flow", shown);
        Assert.DoesNotContain("Foreign boxing", shown);
        Assert.DoesNotContain("Retired spin", shown);
        Assert.DoesNotContain(g.FullSession.Id.ToString(), shown);
        Assert.Equal(2, chat.Calls.Count);

        await using var db = SeedDb();
        var logged = await db.AiUsageLogs.IgnoreQueryFilters().SingleAsync(u => u.WorkspaceId == g.Workspace.Id && u.Feature == AiUsageFeature.Coach);
        Assert.Equal((g.Member.Id, 500, 100, 0.003m, true), (logged.UserId, logged.PromptTokens, logged.CompletionTokens, logged.CostUsd, logged.Success));
        Assert.Equal(2, await db.CoachPlanItems.IgnoreQueryFilters().CountAsync(i => i.PlanId == plan.Id));
    }

    /// <summary>A session id the tools never showed (invented, another gym's, a full one) is dropped; with none left nothing is saved.</summary>
    [Fact]
    public async Task Picks_the_tools_did_not_show_are_dropped()
    {
        var g = await SeedAsync();
        var otherGym = await SeedGymAsync();
        var foreign = await SeedServiceAsync(otherGym.Id, "Foreign boxing", ServiceKind.Class);
        var foreignSession = await SeedSessionAsync(otherGym.Id, foreign.Id, 2);

        await using var ctx = As(g.Member.Id, g.Member.Email!, workspaceId: g.Workspace.Id);
        ctx.Get<FakeChatModelClient>().Respond = TwoRounds(_ => Plan(
            (foreignSession.Id, "Not mine."), (Guid.NewGuid(), "Invented."), (g.FullSession.Id, "Full."), (g.YogaSession.Id, "Fine."), (g.YogaSession.Id, "Twice.")));

        var plan = (await ctx.Sender.Send(new CreateCoachPlanCommand(Request()))).Value!;

        var item = Assert.Single(plan.Items);
        Assert.Equal((g.YogaSession.Id, "Fine."), (item.SessionId, item.Note));

        // A new context: the scripted model counts its calls per context.
        await using var again = As(g.Member.Id, g.Member.Email!, workspaceId: g.Workspace.Id);
        again.Get<FakeChatModelClient>().Respond = TwoRounds(_ => Plan((foreignSession.Id, "Not mine."), (Guid.NewGuid(), "Invented.")));
        var none = await again.Sender.Send(new CreateCoachPlanCommand(Request()));

        Assert.Equal(("Coach.NoMatchingSessions", ErrorType.Validation), (none.Error.Code, none.Error.Type));
        await using var db = SeedDb();
        Assert.Equal(1, await db.CoachPlans.IgnoreQueryFilters().CountAsync(p => p.WorkspaceId == g.Workspace.Id));
    }

    /// <summary>The model gets at most four tool calls, then one more call without tools to answer.</summary>
    [Fact]
    public async Task Tool_calls_stop_at_four()
    {
        var g = await SeedAsync();
        await using var ctx = As(g.Member.Id, g.Member.Email!, workspaceId: g.Workspace.Id);
        var chat = ctx.Get<FakeChatModelClient>();
        chat.Respond = (request, _) => request.Tools is { Count: > 0 }
            ? ChatResponse.Calls([Call(Guid.NewGuid().ToString("N"), CoachPlanning.ListSessions, """{"days":14}""")])
            : ChatResponse.Text(Plan((g.YogaSession.Id, "Fine.")), 10, 5, 0);

        var result = await ctx.Sender.Send(new CreateCoachPlanCommand(Request()));

        Assert.True(result.IsSuccess, result.Error.Code);
        Assert.Equal(5, chat.Calls.Count);
        Assert.Equal(4, chat.Calls[^1].Messages.Count(m => m.Role == ChatRole.Tool));
        Assert.Null(chat.Calls[^1].Tools);
    }

    /// <summary>Tools answer bad arguments and unknown tools with an error text instead of failing the plan.</summary>
    [Fact]
    public async Task Bad_tool_calls_are_answered_with_an_error_for_the_model()
    {
        var g = await SeedAsync();
        await using var ctx = As(g.Member.Id, g.Member.Email!, workspaceId: g.Workspace.Id);
        var chat = ctx.Get<FakeChatModelClient>();
        chat.Respond = (request, call) => call == 1
            ? ChatResponse.Calls([
                Call("1", "delete_everything"), Call("2", CoachPlanning.ListSessions, "{not json"),
                Call("3", CoachPlanning.ListSessions, $$"""{"serviceId":"{{Guid.NewGuid()}}"}"""), Call("4", CoachPlanning.GetMyProfile)])
            : ChatResponse.Text("""{"summary":"Nothing fits.","items":[]}""");

        var result = await ctx.Sender.Send(new CreateCoachPlanCommand(Request()));

        Assert.Equal("Coach.NoMatchingSessions", result.Error.Code);
        var answers = chat.Calls[1].Messages.Where(m => m.Role == ChatRole.Tool).Select(m => m.Content!).ToList();
        Assert.Contains("Unknown tool", answers[0]);
        Assert.Contains("not valid JSON", answers[1]);
        Assert.Contains("Unknown serviceId", answers[2]);
        Assert.Contains("get stronger", answers[3]);
    }

    /// <summary>An answer that is not a plan, a provider that is down and a refusal are 503 or 429; the call is logged as failed and nothing is saved.</summary>
    [Theory]
    [InlineData("text", "Coach.Unavailable", ErrorType.ServiceUnavailable)]
    [InlineData("down", "Coach.Unavailable", ErrorType.ServiceUnavailable)]
    [InlineData("limit", "Coach.RateLimited", ErrorType.TooManyRequests)]
    public async Task Failures_are_503_or_429_and_save_nothing(string kind, string code, ErrorType type)
    {
        var g = await SeedAsync();
        await using var ctx = As(g.Member.Id, g.Member.Email!, workspaceId: g.Workspace.Id);
        ctx.Get<FakeChatModelClient>().Respond = (_, _) => kind switch
        {
            "text" => ChatResponse.Text("Sure, here is a plan: do squats."),
            "down" => ChatResponse.Failed("HTTP 502"),
            _ => ChatResponse.Failed("HTTP 429", ChatFailure.RateLimited),
        };

        var result = await ctx.Sender.Send(new CreateCoachPlanCommand(Request()));

        Assert.Equal((code, type), (result.Error.Code, result.Error.Type));
        await using var db = SeedDb();
        Assert.Equal(0, await db.CoachPlans.IgnoreQueryFilters().CountAsync(p => p.WorkspaceId == g.Workspace.Id));
        Assert.Equal(kind != "text", !(await db.AiUsageLogs.IgnoreQueryFilters().SingleAsync(u => u.WorkspaceId == g.Workspace.Id && u.Feature == AiUsageFeature.Coach)).Success);
    }

    /// <summary>With no chat model set up nothing is called.</summary>
    [Fact]
    public async Task Without_a_chat_model_the_answer_is_503()
    {
        var g = await SeedAsync();
        await using var ctx = As(g.Member.Id, g.Member.Email!, workspaceId: g.Workspace.Id);
        var chat = ctx.Get<FakeChatModelClient>();
        chat.IsAvailable = false;

        var result = await ctx.Sender.Send(new CreateCoachPlanCommand(Request()));

        Assert.Equal(("Coach.Unavailable", ErrorType.ServiceUnavailable), (result.Error.Code, result.Error.Type));
        Assert.Empty(chat.Calls);
    }

    /// <summary>A plan is its member's own: another member's id and an unknown id are the same 404; reading it back gives the same plan.</summary>
    [Fact]
    public async Task Plan_can_be_read_back_by_its_owner_only()
    {
        var g = await SeedAsync();
        var other = await SeedMemberAsync(g.Workspace.Id, "Other2");
        Guid planId;
        await using (var mine = As(g.Member.Id, g.Member.Email!, workspaceId: g.Workspace.Id))
        {
            mine.Get<FakeChatModelClient>().Respond = TwoRounds(_ => Plan((g.YogaSession.Id, "Fine.")));
            var created = (await mine.Sender.Send(new CreateCoachPlanCommand(Request()))).Value!;
            planId = created.Id;
            Assert.Equal(created, (await mine.Sender.Send(new GetCoachPlanQuery(planId))).Value, new PlanComparer());
        }

        await using var theirs = As(other.Id, other.Email!, workspaceId: g.Workspace.Id);
        Assert.Equal("Coach.PlanNotFound", (await theirs.Sender.Send(new GetCoachPlanQuery(planId))).Error.Code);
        Assert.Equal("Coach.PlanNotFound", (await theirs.Sender.Send(new GetCoachPlanQuery(Guid.NewGuid()))).Error.Code);
    }

    private sealed class PlanComparer : IEqualityComparer<CoachPlanDto?>
    {
        public bool Equals(CoachPlanDto? x, CoachPlanDto? y) =>
            x is not null && y is not null && (x.Id, x.Status, x.Goal, x.Summary) == (y.Id, y.Status, y.Goal, y.Summary)
            && x.Items.Select(i => (i.Id, i.SessionId, i.Note)).SequenceEqual(y.Items.Select(i => (i.Id, i.SessionId, i.Note)));

        public int GetHashCode(CoachPlanDto? obj) => obj?.Id.GetHashCode() ?? 0;
    }

    /// <summary>A goal that is empty or too long, too many preferred times and a time that ends before it starts are refused before the model is called.</summary>
    [Fact]
    public async Task Request_is_validated()
    {
        var g = await SeedAsync();
        await using var ctx = As(g.Member.Id, g.Member.Email!, workspaceId: g.Workspace.Id);
        var slot = new PreferredTimeSlot(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(9, 0));

        var bad = new[]
        {
            Request(goal: " "),
            Request(goal: new string('g', 501)),
            Request() with { PreferredTimes = Enumerable.Repeat(slot, 22).ToList() },
            Request() with { PreferredTimes = [slot with { From = new TimeOnly(9, 0), To = new TimeOnly(8, 0) }] },
            Request() with { Notes = new string('n', 501) },
        };
        foreach (var request in bad)
            Assert.Equal(ErrorType.Validation, (await ctx.Sender.Send(new CreateCoachPlanCommand(request))).Error.Type);

        Assert.Empty(ctx.Get<FakeChatModelClient>().Calls);
    }

    /// <summary>The answer is read from plain JSON, JSON in a code fence or with text around it; anything else is not a plan.</summary>
    [Theory]
    [InlineData("""{"summary":"S","items":[]}""", "S", 0)]
    [InlineData("Here you go:\n```json\n{\"summary\":\"S\",\"items\":[{\"sessionId\":\"11111111-1111-1111-1111-111111111111\",\"note\":\"n\"}]}\n```", "S", 1)]
    [InlineData("""{"summary":"S","items":[{"sessionId":"nope"},{"note":"x"},7]}""", "S", 0)]
    public void Answer_is_read_leniently(string content, string summary, int picks)
    {
        var plan = CoachPlanning.ParseAnswer(content);

        Assert.NotNull(plan);
        Assert.Equal((summary, picks), (plan.Summary, plan.Picks.Count));
    }

    /// <summary>Text with no summary, no JSON or broken JSON is not a plan.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("no json here")]
    [InlineData("""{"items":[]}""")]
    [InlineData("""{"summary":"  ","items":[]}""")]
    [InlineData("""{"summary": "S", "items": [""")]
    public void Answer_without_a_summary_is_not_a_plan(string? content) => Assert.Null(CoachPlanning.ParseAnswer(content));
}
