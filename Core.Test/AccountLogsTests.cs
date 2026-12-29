using Core.Application.Features.AccountLogs.Queries.GetMyLogs;
using Core.Domain.Activity;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

[Collection("Integration")]
public sealed class AccountLogsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const int PageSize = 5;

    [Fact]
    public async Task GetMyLogs_first_page_returns_five_groups_and_loadable_true()
    {
        var user = await SeedUserWithGroupsAsync(12);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyLogsQuery(ActivityIndex: 1));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal(PageSize, result.Value!.Data.Count);
        Assert.True(result.Value.Loadable);
    }

    [Fact]
    public async Task GetMyLogs_last_page_returns_loadable_false()
    {
        var user = await SeedUserWithGroupsAsync(7);

        // Page 1 has 5, page 2 has 2 → loadable:false
        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyLogsQuery(ActivityIndex: 2));

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.Data.Count > 0);
        Assert.False(result.Value.Loadable);
    }

    [Fact]
    public async Task GetMyLogs_is_user_scoped()
    {
        var userA = await SeedUserWithGroupsAsync(3);
        var userB = await SeedUserWithGroupsAsync(6);

        await using var ctx = As(userA.Id, userA.Email);
        var result = await ctx.Sender.Send(new GetMyLogsQuery(ActivityIndex: 1));

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value!.Data.Count);
        Assert.False(result.Value.Loadable);
    }

    [Fact]
    public async Task GetMyLogs_anonymous_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new GetMyLogsQuery(ActivityIndex: 1));
        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>A huge page number lands past the end: never a negative offset, never a wrap back to an earlier page.</summary>
    [Theory]
    [InlineData(500_000_000)] // the offset turns negative in 32-bit arithmetic
    [InlineData(858_993_461)] // the offset wraps to 4 in 32-bit arithmetic
    public async Task GetMyLogs_a_huge_page_number_is_an_empty_page(int activityIndex)
    {
        var user = await SeedUserWithGroupsAsync(7);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyLogsQuery(activityIndex));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Empty(result.Value!.Data);
        Assert.False(result.Value.Loadable);
    }

    private async Task<User> SeedUserWithGroupsAsync(int groupCount)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"logs-{Uid()}@test.local",
            PasswordHash = "x",
            IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };

        await using var db = SeedDb();
        db.Users.Add(user);

        for (var i = 0; i < groupCount; i++)
        {
            var group = new UserActivityGroup
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Date = DateTimeOffset.UtcNow.AddDays(-i).ToUnixTimeSeconds(),
                Events = [
                    new UserActivityEvent
                    {
                        Id = Guid.NewGuid(),
                        Type = "comment",
                        DateTime = DateTimeOffset.UtcNow.AddDays(-i).ToUnixTimeSeconds(),
                        Status = 0
                    }
                ]
            };
            db.UserActivityGroups.Add(group);
        }

        await db.SaveChangesAsync();
        return user;
    }
}
