using Core.Application.Common.GymTime;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Ai.Usage.GetAiUsage;
using Core.Domain.Ai;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>The AI usage page data (<c>GET /ai-usage</c>, M11.10-B, F26).</summary>
[Collection("Integration")]
public sealed class AiUsageTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // UTC+14 with no daylight saving: the gym's day is far from the UTC day, so UTC date maths would fail here.
    private const string Zone = "Pacific/Kiritimati";

    private static readonly TimeZoneInfo GymZone = TimeZoneInfo.FindSystemTimeZoneById(Zone);

    private async Task<(Workspace Gym, User Admin)> SeedGymAsync(Guid? roleId = null)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"usage-{Uid()}", TimeZone = Zone, Kind = WorkspaceKind.Managed };
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"u-{Uid()}@test.local", FirstName = "Usage", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = roleId ?? AdminRoleId,
            Status = MembershipStatus.Active, IsActive = true, JoinedAt = DateTimeOffset.UtcNow.AddDays(-30),
        });
        await db.SaveChangesAsync();
        return (gym, user);
    }

    private async Task AddUsageAsync(
        Workspace gym, DateTimeOffset createdAt, AiUsageFeature feature, int prompt, int completion, decimal cost, bool success = true)
    {
        await using var db = SeedDb();
        db.AiUsageLogs.Add(new AiUsageLog
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, Feature = feature, Model = "test-model", PromptTokens = prompt,
            CompletionTokens = completion, CostUsd = cost, LatencyMs = 100, Success = success, CreatedAt = createdAt,
        });
        await db.SaveChangesAsync();
    }

    private async Task<Core.Application.Common.Result<AiUsageDto>> GetAsync(User caller, Workspace gym, DateOnly? from, DateOnly? to)
    {
        await using var ctx = As(caller.Id, caller.Email!, workspaceId: gym.Id);
        return await ctx.Sender.Send(new GetAiUsageQuery(from, to));
    }

    /// <summary>
    /// Rows are grouped by gym-local day and feature, oldest day first; failed calls count; rows outside the range and of
    /// another gym are left out; the totals are the sums of the items.
    /// </summary>
    [Fact]
    public async Task Sums_the_rows_per_gym_local_day_and_feature()
    {
        var (gym, admin) = await SeedGymAsync();
        var (other, _) = await SeedGymAsync();
        var day1 = new DateOnly(2026, 12, 20);
        var day2 = day1.AddDays(1);

        // 23:30 and 00:30 local are on different local days although they are one hour apart.
        await AddUsageAsync(gym, GymTime.ToUtcLenient(day1, new TimeOnly(23, 30), GymZone), AiUsageFeature.Assistant, 100, 20, 0.001m);
        await AddUsageAsync(gym, GymTime.ToUtcLenient(day1, new TimeOnly(10, 0), GymZone), AiUsageFeature.Assistant, 50, 10, 0.0005m, success: false);
        await AddUsageAsync(gym, GymTime.ToUtcLenient(day1, new TimeOnly(10, 0), GymZone), AiUsageFeature.Embedding, 300, 0, 0.0001m);
        await AddUsageAsync(gym, GymTime.ToUtcLenient(day2, new TimeOnly(0, 30), GymZone), AiUsageFeature.Assistant, 7, 3, 0.00002m);
        await AddUsageAsync(gym, GymTime.ToUtcLenient(day1.AddDays(-1), new TimeOnly(12, 0), GymZone), AiUsageFeature.Coach, 9, 9, 1m);
        await AddUsageAsync(gym, GymTime.ToUtcLenient(day2.AddDays(1), new TimeOnly(12, 0), GymZone), AiUsageFeature.Coach, 9, 9, 1m);
        await AddUsageAsync(other, GymTime.ToUtcLenient(day1, new TimeOnly(10, 0), GymZone), AiUsageFeature.Assistant, 999, 999, 9m);

        var result = await GetAsync(admin, gym, day1, day2);

        Assert.True(result.IsSuccess);
        var dto = result.Value!;
        Assert.Collection(dto.Items,
            a =>
            {
                Assert.Equal((day1, "Assistant", 2, 150L, 30L, 0.0015m), (a.Date, a.Feature, a.Requests, a.PromptTokens, a.CompletionTokens, a.CostUsd));
            },
            e =>
            {
                Assert.Equal((day1, "Embedding", 1, 300L, 0L, 0.0001m), (e.Date, e.Feature, e.Requests, e.PromptTokens, e.CompletionTokens, e.CostUsd));
            },
            b =>
            {
                Assert.Equal((day2, "Assistant", 1, 7L, 3L, 0.00002m), (b.Date, b.Feature, b.Requests, b.PromptTokens, b.CompletionTokens, b.CostUsd));
            });
        Assert.Equal(new AiUsageTotalsDto(4, 457, 33, 0.00162m), dto.Totals);
    }

    /// <summary>An empty range answers zero totals and no items.</summary>
    [Fact]
    public async Task An_empty_range_answers_zeros()
    {
        var (gym, admin) = await SeedGymAsync();
        var day = new DateOnly(2026, 12, 20);

        var result = await GetAsync(admin, gym, day, day);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!.Items);
        Assert.Equal(new AiUsageTotalsDto(0, 0, 0, 0m), result.Value.Totals);
    }

    /// <summary>Only a gym admin may read the usage: a member gets 403 <c>Workspace.NotAdmin</c>.</summary>
    [Fact]
    public async Task A_member_is_refused()
    {
        var (gym, member) = await SeedGymAsync(GymRoles.MemberId);
        var day = new DateOnly(2026, 12, 20);

        var result = await GetAsync(member, gym, day, day);

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.NotAdmin", result.Error.Code);
    }

    /// <summary>Both dates are required, <c>from</c> may not be after <c>to</c>, and the range is at most 92 days.</summary>
    [Fact]
    public async Task Rejects_a_missing_reversed_or_too_long_range()
    {
        var (gym, admin) = await SeedGymAsync();
        var day = new DateOnly(2026, 12, 20);

        Assert.Equal("Validation.Failed", (await GetAsync(admin, gym, null, day)).Error.Code);
        Assert.Equal("Validation.Failed", (await GetAsync(admin, gym, day, null)).Error.Code);
        Assert.Equal("Validation.Failed", (await GetAsync(admin, gym, day, day.AddDays(-1))).Error.Code);
        Assert.Equal("Validation.Failed", (await GetAsync(admin, gym, day, day.AddDays(92))).Error.Code);
        Assert.True((await GetAsync(admin, gym, day, day.AddDays(91))).IsSuccess);
    }
}
