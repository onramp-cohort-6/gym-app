using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Chat;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;
using Xunit.Abstractions;

namespace Core.Test;

/// <summary>
/// M8.2-D the last message of a conversation on a large channel: the answer is the newest VISIBLE message (a deleted one still
/// shows, with no text; one of a member the gym hides never does), and the read takes the same short time however many messages
/// the channel holds. The timing is printed, not asserted, so a slow machine never fails the suite.
/// </summary>
[Collection("Integration")]
public sealed class ChatLastMessageScaleTests(PgContainerFixture pg, ITestOutputHelper output) : IntegrationTestBase(pg)
{
    private const int Messages = 50_000;

    private async Task<User> SeedUserAsync(Guid gymId, string first, DateTimeOffset? hiddenAt = null, DateTimeOffset? leftAt = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"scale-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = first, LastName = "Member", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = GymRoles.MemberId, Status = MembershipStatus.Active,
            IsActive = leftAt is null, JoinedAt = DateTimeOffset.UtcNow.AddDays(-60), ContentHiddenAt = hiddenAt, LeftAt = leftAt,
        });
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>Fifty thousand messages in the General channel: the newest visible one is found, and the time stays small.</summary>
    [Fact]
    public async Task The_last_message_of_a_large_channel_is_the_newest_visible_one()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"scale-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        var general = new Conversation { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Type = ConversationType.GymChannel, Name = "General" };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(gym);
            db.Conversations.Add(general);
            await db.SaveChangesAsync();
        }
        var now = DateTimeOffset.UtcNow;
        var me = await SeedUserAsync(gym.Id, "Me");
        var sam = await SeedUserAsync(gym.Id, "Sam");
        // Left a minute ago with their content hidden: everything they sent until then is hidden from everyone.
        var gone = await SeedUserAsync(gym.Id, "Gone", hiddenAt: now.AddMinutes(-1), leftAt: now.AddMinutes(-1));

        await using (var db = SeedDb())
        {
            db.ChangeTracker.AutoDetectChangesEnabled = false;
            for (var offset = 0; offset < Messages; offset += 5_000)
            {
                var batch = new List<Message>(5_000);
                for (var i = offset; i < offset + 5_000; i++)
                {
                    batch.Add(new Message
                    {
                        Id = Guid.NewGuid(), WorkspaceId = gym.Id, ConversationId = general.Id,
                        SenderUserId = i % 2 == 0 ? sam.Id : me.Id, Body = $"m{i}", Status = MessageStatus.Sent,
                        SentAt = now.AddHours(-24).AddSeconds(i),
                    });
                }
                db.Messages.AddRange(batch);
                await db.SaveChangesAsync();
                db.ChangeTracker.Clear();
            }
            // The newest message of all is a hidden member's; the newest visible one is Sam's, and it is deleted.
            db.Messages.AddRange(
                new Message
                {
                    Id = Guid.NewGuid(), WorkspaceId = gym.Id, ConversationId = general.Id, SenderUserId = gone.Id,
                    Body = "secret", Status = MessageStatus.Sent, SentAt = now.AddMinutes(-2),
                },
                new Message
                {
                    Id = Guid.NewGuid(), WorkspaceId = gym.Id, ConversationId = general.Id, SenderUserId = sam.Id,
                    Body = "deleted words", Status = MessageStatus.Deleted, DeletedAt = now.AddMinutes(-3), SentAt = now.AddMinutes(-3),
                });
            await db.SaveChangesAsync();
            await db.Database.ExecuteSqlRawAsync("ANALYZE \"Messages\"");
        }

        await using var ctx = As(me.Id, me.Email!, workspaceId: gym.Id);
        await ctx.Get<ICallerContextService>().GetAsync();
        var repository = ctx.Get<IChatRepository>();
        await repository.GetLastMessagesAsync([general.Id]); // warm up the plan
        var watch = Stopwatch.StartNew();
        var last = await repository.GetLastMessagesAsync([general.Id]);
        watch.Stop();
        output.WriteLine($"GetLastMessagesAsync over {Messages + 2} messages: {watch.Elapsed.TotalMilliseconds:F1} ms");

        var (conversationId, message) = Assert.Single(last);
        Assert.Equal(general.Id, conversationId);
        Assert.Equal(MessageStatus.Deleted, message.Status);
        Assert.Equal("", message.Body);
        Assert.Equal(sam.Id, message.SenderUserId);
    }

    /// <summary>Several conversations in one call: each gets its own newest visible message; one with no message gets none.</summary>
    [Fact]
    public async Task Each_conversation_gets_its_own_last_message_and_an_empty_one_gets_none()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"scale-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        var a = new Conversation { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Type = ConversationType.GymChannel, Name = "General" };
        var b = new Conversation { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Type = ConversationType.Direct, DirectKey = $"k-{Uid()}" };
        var empty = new Conversation { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Type = ConversationType.Direct, DirectKey = $"k-{Uid()}" };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(gym);
            db.Conversations.AddRange(a, b, empty);
            await db.SaveChangesAsync();
        }
        var me = await SeedUserAsync(gym.Id, "Me");
        var now = DateTimeOffset.UtcNow;
        await using (var db = SeedDb())
        {
            db.Messages.AddRange(
                new Message { Id = Guid.NewGuid(), WorkspaceId = gym.Id, ConversationId = a.Id, SenderUserId = me.Id, Body = "a1", Status = MessageStatus.Sent, SentAt = now.AddMinutes(-5) },
                new Message { Id = Guid.NewGuid(), WorkspaceId = gym.Id, ConversationId = a.Id, SenderUserId = me.Id, Body = "a2", Status = MessageStatus.Sent, SentAt = now.AddMinutes(-4) },
                new Message { Id = Guid.NewGuid(), WorkspaceId = gym.Id, ConversationId = b.Id, SenderUserId = me.Id, Body = "b1", Status = MessageStatus.Sent, SentAt = now.AddMinutes(-9) });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(me.Id, me.Email!, workspaceId: gym.Id);
        await ctx.Get<ICallerContextService>().GetAsync();
        var last = await ctx.Get<IChatRepository>().GetLastMessagesAsync([a.Id, b.Id, empty.Id]);

        Assert.Equal(["a2", "b1"], last.OrderBy(x => x.ConversationId == a.Id ? 0 : 1).Select(x => x.Message.Body));
        Assert.DoesNotContain(last, x => x.ConversationId == empty.Id);
    }
}
