using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Domain.Chat;
using Core.Domain.Identity;
using Core.Domain.Moderation;
using Core.Domain.Social;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M8.0-B schema (ER v4.2, Modules 8 and 9): conversations, participants, messages, report cases, reports and
/// moderation actions on the real database: uniqueness rules, the report target check and the gym filter.
/// </summary>
[Collection("Integration")]
public sealed class ChatModerationSchemaTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private CoreDbContext Db(Guid workspaceId)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        scope.UseWorkspace(workspaceId);
        return new(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);
    }

    private async Task<(Workspace Gym, User A, User B)> SeedGymAndTwoUsersAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"c-{Uid()}" };
        var a = new User { Id = Guid.NewGuid(), Email = $"c-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        var b = new User { Id = Guid.NewGuid(), Email = $"c-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        await using var seed = SeedDb();
        seed.Workspaces.Add(gym);
        seed.Users.AddRange(a, b);
        await seed.SaveChangesAsync();
        return (gym, a, b);
    }

    private static Conversation Direct(Guid gymId, Guid a, Guid b) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, Type = ConversationType.Direct, DirectKey = Conversation.DirectKeyFor(a, b),
    };

    private static Conversation Channel(Guid gymId) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, Type = ConversationType.GymChannel, Name = "General",
    };

    /// <summary>A direct chat with its participants and a message saves with the defaults; the key is the same in both orders.</summary>
    [Fact]
    public async Task Direct_chat_saves_with_defaults()
    {
        var (gym, a, b) = await SeedGymAndTwoUsersAsync();
        var chat = Direct(gym.Id, a.Id, b.Id);
        var now = DateTimeOffset.UtcNow;
        await using (var db = Db(gym.Id))
        {
            db.Conversations.Add(chat);
            db.ConversationParticipants.AddRange(
                new ConversationParticipant { ConversationId = chat.Id, UserId = a.Id, WorkspaceId = gym.Id, JoinedAt = now },
                new ConversationParticipant { ConversationId = chat.Id, UserId = b.Id, WorkspaceId = gym.Id, JoinedAt = now });
            db.Messages.Add(new Message
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, ConversationId = chat.Id, SenderUserId = a.Id, Body = "Leg day?", SentAt = now,
            });
            await db.SaveChangesAsync();
        }

        await using var read = Db(gym.Id);
        var saved = await read.Conversations.SingleAsync(c => c.Id == chat.Id);
        Assert.Equal(ConversationStatus.Open, saved.Status);
        Assert.Equal(Conversation.DirectKeyFor(b.Id, a.Id), saved.DirectKey);
        Assert.Equal(2, await read.ConversationParticipants.CountAsync(p => p.ConversationId == chat.Id));
        Assert.Equal(MessageStatus.Sent, (await read.Messages.SingleAsync(m => m.ConversationId == chat.Id)).Status);
    }

    /// <summary>Two members have at most one direct chat in a gym.</summary>
    [Fact]
    public async Task Second_direct_chat_for_the_same_pair_is_refused()
    {
        var (gym, a, b) = await SeedGymAndTwoUsersAsync();
        await using (var db = Db(gym.Id))
        {
            db.Conversations.Add(Direct(gym.Id, a.Id, b.Id));
            await db.SaveChangesAsync();
        }

        await using var second = Db(gym.Id);
        second.Conversations.Add(Direct(gym.Id, b.Id, a.Id));
        await Assert.ThrowsAsync<DbUpdateException>(() => second.SaveChangesAsync());
    }

    /// <summary>A gym has one General channel, and a direct chat must carry its key.</summary>
    [Fact]
    public async Task Gym_has_one_channel_and_direct_chat_needs_a_key()
    {
        var (gym, _, _) = await SeedGymAndTwoUsersAsync();
        await using (var db = Db(gym.Id))
        {
            db.Conversations.Add(Channel(gym.Id));
            await db.SaveChangesAsync();
        }

        await using (var second = Db(gym.Id))
        {
            second.Conversations.Add(Channel(gym.Id));
            await Assert.ThrowsAsync<DbUpdateException>(() => second.SaveChangesAsync());
        }

        await using var noKey = Db(gym.Id);
        noKey.Conversations.Add(new Conversation { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Type = ConversationType.Direct });
        await Assert.ThrowsAsync<DbUpdateException>(() => noKey.SaveChangesAsync());
    }

    /// <summary>A case points to exactly one target that matches its type, and a member reports a case only once.</summary>
    [Fact]
    public async Task Report_case_target_and_one_report_per_member()
    {
        var (gym, a, b) = await SeedGymAndTwoUsersAsync();
        var now = DateTimeOffset.UtcNow;
        var post = new Post { Id = Guid.NewGuid(), WorkspaceId = gym.Id, AuthorUserId = a.Id, Type = PostType.Post };
        var reportCase = new ReportCase
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, TargetType = ReportTargetType.Post, PostId = post.Id,
            ReportedUserId = a.Id, ReportCount = 1, FirstReportedAt = now,
        };
        await using (var db = Db(gym.Id))
        {
            db.Posts.Add(post);
            db.ReportCases.Add(reportCase);
            db.Reports.Add(new Report
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, CaseId = reportCase.Id, ReporterUserId = b.Id,
                Reason = ReportReason.Spam, ReportedTextCopy = "buy now",
            });
            db.ModerationActions.Add(new ModerationAction
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, CaseId = reportCase.Id, ActionByUserId = b.Id, Action = ModerationActionType.Note,
            });
            await db.SaveChangesAsync();
        }

        await using (var twice = Db(gym.Id))
        {
            twice.Reports.Add(new Report
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, CaseId = reportCase.Id, ReporterUserId = b.Id, Reason = ReportReason.Other,
            });
            await Assert.ThrowsAsync<DbUpdateException>(() => twice.SaveChangesAsync());
        }

        await using var wrongTarget = Db(gym.Id);
        wrongTarget.ReportCases.Add(new ReportCase
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, TargetType = ReportTargetType.Comment, PostId = post.Id,
            ReportedUserId = a.Id, FirstReportedAt = now,
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => wrongTarget.SaveChangesAsync());
    }

    /// <summary>The gym filter hides another gym's conversations.</summary>
    [Fact]
    public async Task Another_gyms_chats_are_hidden()
    {
        var (gymA, a, b) = await SeedGymAndTwoUsersAsync();
        var (gymB, _, _) = await SeedGymAndTwoUsersAsync();
        var chat = Direct(gymA.Id, a.Id, b.Id);
        await using (var db = Db(gymA.Id))
        {
            db.Conversations.Add(chat);
            await db.SaveChangesAsync();
        }

        await using var other = Db(gymB.Id);
        Assert.False(await other.Conversations.AnyAsync(c => c.Id == chat.Id));
    }
}
