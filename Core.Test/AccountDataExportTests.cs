using Core.Application.Features.Account.Queries.ExportMyData;
using Core.Domain.Audit;
using Core.Domain.Identity;
using Core.Domain.Tickets;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for the self-service data export: aggregates profile, activity log,
/// and ticket history scoped to the caller only.
/// </summary>
[Collection("Integration")]
public sealed class AccountDataExportTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    [Fact]
    public async Task ExportMyData_includes_profile_activity_and_tickets_for_the_caller_only()
    {
        var user = await SeedUserAsync();
        var otherUser = await SeedUserAsync();

        await SeedActivityLogAsync(user.Id, "ProfileUpdated");
        await SeedActivityLogAsync(otherUser.Id, "ProfileUpdated"); // must not leak into user's export

        await SeedTicketAsync(user.Id, "My ticket");
        await SeedTicketAsync(otherUser.Id, "Someone else's ticket");

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new ExportMyDataQuery());

        Assert.True(result.IsSuccess, result.Error.Message);
        var export = result.Value!;

        Assert.Equal(user.Id, export.Profile.UserId);
        Assert.Equal(user.Email, export.Profile.Email);

        Assert.Single(export.ActivityLog);
        Assert.Equal("ProfileUpdated", export.ActivityLog[0].Action);
        Assert.Equal(1, export.TotalActivityLogCount);

        Assert.Single(export.Tickets);
        Assert.Equal("My ticket", export.Tickets[0].Title);
        Assert.Equal(1, export.TotalTicketCount);
    }

    [Fact]
    public async Task ExportMyData_for_a_user_with_no_history_returns_empty_sections()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new ExportMyDataQuery());

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!.ActivityLog);
        Assert.Equal(0, result.Value.TotalActivityLogCount);
        Assert.Empty(result.Value.Tickets);
        Assert.Equal(0, result.Value.TotalTicketCount);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<User> SeedUserAsync()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"export-{Uid()}@test.local",
            FirstName = "Export User",
            PasswordHash = "x",
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };

        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        return user;
    }

    private async Task SeedActivityLogAsync(Guid userId, string action)
    {
        await using var db = SeedDb();
        db.ActivityLogs.Add(new ActivityLog
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            EntityType = "User",
            EntityId = userId,
            Action = action,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
    }

    private async Task SeedTicketAsync(Guid createdByUserId, string title)
    {
        await using var db = SeedDb();
        // Tickets now have a real FK to Workspaces, so the workspace must exist.
        var workspaceId = Guid.NewGuid();
        db.Workspaces.Add(new Workspace { Id = workspaceId, Name = $"ws-{Uid()}" });
        await db.SaveChangesAsync();
        db.Tickets.Add(new Ticket
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            CreatedByUserId = createdByUserId,
            Title = title,
            Status = TicketStatus.Open,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = "system"
        });
        await db.SaveChangesAsync();
    }
}
