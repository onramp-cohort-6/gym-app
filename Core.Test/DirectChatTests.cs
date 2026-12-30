using Core.Application.Features.Chat.Commands.DeleteMessage;
using Core.Application.Features.Chat.Commands.MarkConversationRead;
using Core.Application.Features.Chat.Commands.SendMessage;
using Core.Application.Features.Chat.Commands.SetConversationMute;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Chat.Queries.GetConversation;
using Core.Application.Features.Chat.Queries.GetMessages;
using Core.Domain.Chat;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Social;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
using ContractMessageStatus = Core.Application.Features.Gyms.Contracts.MessageStatus;
using ContractConversationType = Core.Application.Features.Gyms.Contracts.ConversationType;

namespace Core.Test;

/// <summary>M8.6-B direct messages between partners on the real database: who may use the chat, send and delete, seen ticks, mute, read-only and story replies.</summary>
[Collection("Integration")]
public sealed class DirectChatTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private sealed record Setup(Workspace Gym, User A, User B, Conversation Chat);

    private async Task<User> SeedMemberAsync(Guid gymId, string first)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"dm-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = first, LastName = "Member", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = GymRoles.MemberId, Status = MembershipStatus.Active,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow.AddDays(-3),
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"dm-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    /// <summary>Two partners of one gym with their direct chat (both participant rows), as an accepted partner request makes it.</summary>
    private async Task<Setup> SeedPartnersAsync(ConversationStatus status = ConversationStatus.Open)
    {
        var gym = await SeedGymAsync();
        var a = await SeedMemberAsync(gym.Id, "Ana");
        var b = await SeedMemberAsync(gym.Id, "Ben");
        var chat = new Conversation
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, Type = ConversationType.Direct, DirectKey = Conversation.DirectKeyFor(a.Id, b.Id), Status = status,
        };
        await using var db = SeedDb();
        db.Conversations.Add(chat);
        foreach (var u in new[] { a, b })
            db.ConversationParticipants.Add(new ConversationParticipant { ConversationId = chat.Id, UserId = u.Id, WorkspaceId = gym.Id, JoinedAt = DateTimeOffset.UtcNow.AddDays(-1) });
        await db.SaveChangesAsync();
        return new Setup(gym, a, b, chat);
    }

    private async Task<Post> SeedStoryAsync(Guid gymId, Guid authorId, DateTimeOffset expiresAt, PostStatus status = PostStatus.Published)
    {
        var story = new Post { Id = Guid.NewGuid(), WorkspaceId = gymId, AuthorUserId = authorId, Type = PostType.Story, Status = status, ExpiresAt = expiresAt, CreatedAt = DateTimeOffset.UtcNow };
        await using var db = SeedDb();
        db.Posts.Add(story);
        await db.SaveChangesAsync();
        return story;
    }

    private async Task<ChatMessageDto> SendAsync(Setup s, User from, string body, Guid? storyId = null)
    {
        await using var ctx = As(from.Id, from.Email!, workspaceId: s.Gym.Id);
        var result = await ctx.Sender.Send(new SendMessageCommand(s.Chat.Id, new SendMessageRequest(body, storyId)));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!;
    }

    /// <summary>Only the two partners can open the chat; another member of the gym and a person of another gym get the same 404.</summary>
    [Fact]
    public async Task Only_the_two_partners_can_use_the_chat()
    {
        var s = await SeedPartnersAsync();
        var outsider = await SeedMemberAsync(s.Gym.Id, "Cy");
        var otherGym = await SeedGymAsync();
        var stranger = await SeedMemberAsync(otherGym.Id, "Di");

        foreach (var (user, gymId) in new[] { (outsider, s.Gym.Id), (stranger, otherGym.Id) })
        {
            await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
            Assert.Equal("Conversation.NotFound", (await ctx.Sender.Send(new GetConversationQuery(s.Chat.Id))).Error.Code);
            Assert.Equal("Conversation.NotFound", (await ctx.Sender.Send(new GetMessagesQuery(s.Chat.Id, null, null))).Error.Code);
            Assert.Equal("Conversation.NotFound", (await ctx.Sender.Send(new SendMessageCommand(s.Chat.Id, new SendMessageRequest("hi", null)))).Error.Code);
            Assert.Equal("Conversation.NotFound", (await ctx.Sender.Send(new MarkConversationReadCommand(s.Chat.Id))).Error.Code);
            Assert.Equal("Conversation.NotFound", (await ctx.Sender.Send(new SetConversationMuteCommand(s.Chat.Id, true))).Error.Code);
        }
    }

    /// <summary>The conversation shows the other partner, and the live events of a direct chat go to the two partners only.</summary>
    [Fact]
    public async Task Send_shows_the_partner_and_tells_both_partners_only()
    {
        var s = await SeedPartnersAsync();

        await using var ctx = As(s.A.Id, s.A.Email!, workspaceId: s.Gym.Id);
        var sent = await ctx.Sender.Send(new SendMessageCommand(s.Chat.Id, new SendMessageRequest("  hello partner  ", null)));
        var conversation = (await ctx.Sender.Send(new GetConversationQuery(s.Chat.Id))).Value!;

        Assert.Equal("hello partner", sent.Value!.Body);
        Assert.Equal(ContractConversationType.Direct, conversation.Type);
        Assert.Equal(s.B.Id, conversation.Partner!.UserId);
        Assert.False(conversation.IsReadOnly);
        var capture = ctx.Get<CapturingChatEventPublisher>();
        Assert.Equal("message.created", Assert.Single(capture.Events).Name);
        Assert.Equivalent(new[] { s.A.Id, s.B.Id }, capture.Audiences.Single());
    }

    /// <summary>2000 characters are fine, 2001 and an empty message are 422.</summary>
    [Fact]
    public async Task The_body_limit_is_2000_characters()
    {
        var s = await SeedPartnersAsync();
        await using var ctx = As(s.A.Id, s.A.Email!, workspaceId: s.Gym.Id);

        Assert.True((await ctx.Sender.Send(new SendMessageCommand(s.Chat.Id, new SendMessageRequest(new string('x', 2000), null)))).IsSuccess);
        Assert.Equal("Validation.Failed", (await ctx.Sender.Send(new SendMessageCommand(s.Chat.Id, new SendMessageRequest(new string('x', 2001), null)))).Error.Code);
        Assert.Equal("Validation.Failed", (await ctx.Sender.Send(new SendMessageCommand(s.Chat.Id, new SendMessageRequest(" ", null)))).Error.Code);
    }

    /// <summary>The sender deletes their own message: it keeps its place, shows Deleted with no text, and the partner is told. The partner cannot delete it.</summary>
    [Fact]
    public async Task Delete_own_shows_deleted_and_only_the_sender_may()
    {
        var s = await SeedPartnersAsync();
        var message = await SendAsync(s, s.A, "secret-dm-text-4411");

        await using (var partner = As(s.B.Id, s.B.Email!, workspaceId: s.Gym.Id))
            Assert.Equal("Message.NotFound", (await partner.Sender.Send(new DeleteMessageCommand(s.Chat.Id, message.Id))).Error.Code);

        await using var ctx = As(s.A.Id, s.A.Email!, workspaceId: s.Gym.Id);
        Assert.True((await ctx.Sender.Send(new DeleteMessageCommand(s.Chat.Id, message.Id))).IsSuccess);
        var page = (await ctx.Sender.Send(new GetMessagesQuery(s.Chat.Id, null, null))).Value!;

        var row = Assert.Single(page.Items);
        Assert.Equal(ContractMessageStatus.Deleted, row.Status);
        Assert.Equal(string.Empty, row.Body);
        var capture = ctx.Get<CapturingChatEventPublisher>();
        Assert.Equal("message.deleted", capture.Events.Single().Name);
        Assert.Equivalent(new[] { s.A.Id, s.B.Id }, capture.Audiences.Single());
    }

    /// <summary>Reading the chat sets the partner's seen tick, tells both partners, and my own unread messages never count.</summary>
    [Fact]
    public async Task Read_sets_the_seen_tick_for_the_partner()
    {
        var s = await SeedPartnersAsync();
        await SendAsync(s, s.A, "ping");

        await using (var reader = As(s.B.Id, s.B.Email!, workspaceId: s.Gym.Id))
        {
            var receipt = await reader.Sender.Send(new MarkConversationReadCommand(s.Chat.Id));
            Assert.True(receipt.IsSuccess);
            Assert.Equivalent(new[] { s.A.Id, s.B.Id }, reader.Get<CapturingChatEventPublisher>().Audiences.Single());
        }

        await using var ctx = As(s.A.Id, s.A.Email!, workspaceId: s.Gym.Id);
        Assert.NotNull((await ctx.Sender.Send(new GetConversationQuery(s.Chat.Id))).Value!.PartnerLastReadAt);
    }

    /// <summary>Mute is per person and idempotent: it shows on my side only.</summary>
    [Fact]
    public async Task Mute_is_mine_only_and_idempotent()
    {
        var s = await SeedPartnersAsync();

        await using (var ctx = As(s.A.Id, s.A.Email!, workspaceId: s.Gym.Id))
        {
            Assert.True((await ctx.Sender.Send(new SetConversationMuteCommand(s.Chat.Id, true))).IsSuccess);
            Assert.True((await ctx.Sender.Send(new SetConversationMuteCommand(s.Chat.Id, true))).IsSuccess);
            Assert.True((await ctx.Sender.Send(new GetConversationQuery(s.Chat.Id))).Value!.IsMuted);
        }

        await using (var partner = As(s.B.Id, s.B.Email!, workspaceId: s.Gym.Id))
            Assert.False((await partner.Sender.Send(new GetConversationQuery(s.Chat.Id))).Value!.IsMuted);

        await using var again = As(s.A.Id, s.A.Email!, workspaceId: s.Gym.Id);
        Assert.True((await again.Sender.Send(new SetConversationMuteCommand(s.Chat.Id, false))).IsSuccess);
        Assert.False((await again.Sender.Send(new GetConversationQuery(s.Chat.Id))).Value!.IsMuted);
    }

    /// <summary>After the partnership ends the chat is read-only: history stays readable, sending is 409 Conversation.ReadOnly.</summary>
    [Fact]
    public async Task A_read_only_chat_keeps_its_history_and_refuses_new_messages()
    {
        var s = await SeedPartnersAsync();
        await SendAsync(s, s.A, "before the end");
        await using (var db = SeedDb())
            await db.Conversations.IgnoreQueryFilters().Where(c => c.Id == s.Chat.Id).ExecuteUpdateAsync(u => u.SetProperty(c => c.Status, ConversationStatus.ReadOnly));

        await using var ctx = As(s.B.Id, s.B.Email!, workspaceId: s.Gym.Id);
        Assert.True((await ctx.Sender.Send(new GetConversationQuery(s.Chat.Id))).Value!.IsReadOnly);
        Assert.Equal("before the end", Assert.Single((await ctx.Sender.Send(new GetMessagesQuery(s.Chat.Id, null, null))).Value!.Items).Body);
        var refused = await ctx.Sender.Send(new SendMessageCommand(s.Chat.Id, new SendMessageRequest("too late", null)));
        Assert.Equal("Conversation.ReadOnly", refused.Error.Code);
    }

    /// <summary>A story reply must name a live story of the partner: my own story, a story of someone else, an expired one and an unknown id are 404 Story.NotFound.</summary>
    [Fact]
    public async Task A_story_reply_needs_a_live_story_of_the_partner()
    {
        var s = await SeedPartnersAsync();
        var third = await SeedMemberAsync(s.Gym.Id, "Cy");
        var live = await SeedStoryAsync(s.Gym.Id, s.B.Id, DateTimeOffset.UtcNow.AddHours(5));
        var mine = await SeedStoryAsync(s.Gym.Id, s.A.Id, DateTimeOffset.UtcNow.AddHours(5));
        var others = await SeedStoryAsync(s.Gym.Id, third.Id, DateTimeOffset.UtcNow.AddHours(5));
        var expired = await SeedStoryAsync(s.Gym.Id, s.B.Id, DateTimeOffset.UtcNow.AddHours(-1));

        await using var ctx = As(s.A.Id, s.A.Email!, workspaceId: s.Gym.Id);
        foreach (var bad in new[] { mine.Id, others.Id, expired.Id, Guid.NewGuid() })
            Assert.Equal("Story.NotFound", (await ctx.Sender.Send(new SendMessageCommand(s.Chat.Id, new SendMessageRequest("nice", bad)))).Error.Code);

        var ok = await ctx.Sender.Send(new SendMessageCommand(s.Chat.Id, new SendMessageRequest("nice one", live.Id)));
        Assert.True(ok.IsSuccess, ok.Error.Code);
        Assert.Equal(live.Id, ok.Value!.ReplyToStory!.StoryId);
        Assert.False(ok.Value.ReplyToStory.IsExpired);
    }

    /// <summary>Once the story is past its expiry the reply keeps its place and says the story is expired.</summary>
    [Fact]
    public async Task A_reply_to_a_story_that_expired_later_is_marked_expired()
    {
        var s = await SeedPartnersAsync();
        var story = await SeedStoryAsync(s.Gym.Id, s.B.Id, DateTimeOffset.UtcNow.AddHours(5));
        await SendAsync(s, s.A, "love it", story.Id);
        await using (var db = SeedDb())
            await db.Posts.IgnoreQueryFilters().Where(p => p.Id == story.Id).ExecuteUpdateAsync(u => u.SetProperty(p => p.Status, PostStatus.Expired));

        await using var ctx = As(s.A.Id, s.A.Email!, workspaceId: s.Gym.Id);
        var reply = Assert.Single((await ctx.Sender.Send(new GetMessagesQuery(s.Chat.Id, null, null))).Value!.Items).ReplyToStory;
        Assert.True(reply!.IsExpired);
        Assert.Null(reply.ThumbnailUrl);
    }

    /// <summary>A story its author posted during a stay they left with the content hidden is not live: a new reply is 404 Story.NotFound and an old reply shows expired with no picture.</summary>
    [Fact]
    public async Task A_story_of_an_author_who_left_with_hidden_content_is_not_live()
    {
        var s = await SeedPartnersAsync();
        var story = await SeedStoryAsync(s.Gym.Id, s.B.Id, DateTimeOffset.UtcNow.AddHours(5));
        await SendAsync(s, s.A, "before they left", story.Id);

        await using (var db = SeedDb())
            await db.WorkspaceMemberships.IgnoreQueryFilters().Where(w => w.UserId == s.B.Id && w.WorkspaceId == s.Gym.Id)
                .ExecuteUpdateAsync(u => u
                    .SetProperty(w => w.LeftAt, DateTimeOffset.UtcNow)
                    .SetProperty(w => w.ContentHiddenAt, DateTimeOffset.UtcNow));

        await using var ctx = As(s.A.Id, s.A.Email!, workspaceId: s.Gym.Id);
        var again = await ctx.Sender.Send(new SendMessageCommand(s.Chat.Id, new SendMessageRequest("still there?", story.Id)));
        Assert.Equal("Story.NotFound", again.Error.Code);
        var old = (await ctx.Sender.Send(new GetMessagesQuery(s.Chat.Id, null, null))).Value!.Items.Single(m => m.ReplyToStory is not null).ReplyToStory!;
        Assert.True(old.IsExpired);
        Assert.Null(old.ThumbnailUrl);
    }
}
