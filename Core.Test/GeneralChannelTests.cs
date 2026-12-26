using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces.Repositories;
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
using Core.Test.Infrastructure;
using Xunit;
using ContractMessageStatus = Core.Application.Features.Gyms.Contracts.MessageStatus;
using ContractConversationType = Core.Application.Features.Gyms.Contracts.ConversationType;

namespace Core.Test;

/// <summary>M8.1-B the General channel on the real database: who may use it, messages and paging, delete, read, mute and the events.</summary>
[Collection("Integration")]
public sealed class GeneralChannelTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Secret = "my-secret-text-7731";

    private async Task<(Workspace Gym, Conversation General)> SeedGymWithGeneralAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"chat-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        var general = new Conversation
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, Type = ConversationType.GymChannel, Name = "General",
        };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        db.Conversations.Add(general);
        await db.SaveChangesAsync();
        return (gym, general);
    }

    private async Task<User> SeedMemberAsync(Guid gymId, MembershipStatus status = MembershipStatus.Active, string first = "Sam")
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"chat-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = first, LastName = "Member", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = GymRoles.MemberId, Status = status,
            IsActive = status == MembershipStatus.Active, JoinedAt = DateTimeOffset.UtcNow.AddDays(-3),
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<ChatMessageDto> SendAsync(User user, Guid gymId, Guid conversationId, string body)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        var result = await ctx.Sender.Send(new SendMessageCommand(conversationId, new SendMessageRequest(body, null)));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!;
    }

    private async Task<Application.Common.Paging.CursorPage<ChatMessageDto>> ListAsync(User user, Guid gymId, Guid conversationId, string? cursor = null, int? take = null)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        var result = await ctx.Sender.Send(new GetMessagesQuery(conversationId, cursor, take));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!;
    }

    /// <summary>A member reads the channel: type General, name, not read only, not muted.</summary>
    [Fact]
    public async Task A_member_gets_the_general_channel()
    {
        var (gym, general) = await SeedGymWithGeneralAsync();
        var member = await SeedMemberAsync(gym.Id);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var dto = (await ctx.Sender.Send(new GetConversationQuery(general.Id))).Value!;

        Assert.Equal(ContractConversationType.General, dto.Type);
        Assert.Equal("General", dto.Name);
        Assert.False(dto.IsReadOnly);
        Assert.False(dto.IsMuted);
        Assert.Null(dto.Partner);
    }

    /// <summary>A sent message is trimmed, carries the sender's name, shows to another member, newest first, and raises message.created.</summary>
    [Fact]
    public async Task A_sent_message_is_listed_for_another_member_and_raises_the_event()
    {
        var (gym, general) = await SeedGymWithGeneralAsync();
        var a = await SeedMemberAsync(gym.Id, first: "Amal");
        var b = await SeedMemberAsync(gym.Id, first: "Bilal");

        ChatMessageDto first;
        await using (var ctx = As(a.Id, a.Email!, workspaceId: gym.Id))
        {
            var result = await ctx.Sender.Send(new SendMessageCommand(general.Id, new SendMessageRequest("  hello  ", null)));
            first = result.Value!;
            var sent = Assert.Single(ctx.Get<CapturingChatEventPublisher>().Events);
            Assert.Equal("message.created", sent.Name);
            Assert.Equal(gym.Id, sent.WorkspaceId);
            Assert.Equal($"{general.Id}|{first.Id}|{a.Id}", sent.Payload);
        }
        await SendAsync(b, gym.Id, general.Id, "second");

        var page = await ListAsync(b, gym.Id, general.Id);

        Assert.Equal(["second", "hello"], page.Items.Select(m => m.Body));
        Assert.Equal("Amal Member", page.Items[1].SenderName);
        Assert.Equal(ContractMessageStatus.Sent, first.Status);
        Assert.Null(page.NextCursor);
    }

    /// <summary>The cursor walks the whole history newest first with no gap and no repeat.</summary>
    [Fact]
    public async Task Messages_page_with_a_cursor()
    {
        var (gym, general) = await SeedGymWithGeneralAsync();
        var member = await SeedMemberAsync(gym.Id);
        for (var i = 1; i <= 5; i++)
            await SendAsync(member, gym.Id, general.Id, $"m{i}");

        var first = await ListAsync(member, gym.Id, general.Id, take: 2);
        var second = await ListAsync(member, gym.Id, general.Id, first.NextCursor, take: 2);
        var third = await ListAsync(member, gym.Id, general.Id, second.NextCursor, take: 2);

        Assert.Equal(["m5", "m4"], first.Items.Select(m => m.Body));
        Assert.Equal(["m3", "m2"], second.Items.Select(m => m.Body));
        Assert.Equal(["m1"], third.Items.Select(m => m.Body));
        Assert.Null(third.NextCursor);
    }

    /// <summary>
    /// The text of a deleted or hidden message is never served: the list shows the place, the status and an empty body, in
    /// the JSON too, while the row keeps its text for the 30-day job (#246).
    /// </summary>
    [Fact]
    public async Task A_deleted_or_hidden_message_never_returns_its_text()
    {
        var (gym, general) = await SeedGymWithGeneralAsync();
        var sender = await SeedMemberAsync(gym.Id);
        var reader = await SeedMemberAsync(gym.Id);
        var deleted = await SendAsync(sender, gym.Id, general.Id, Secret);
        var hidden = await SendAsync(sender, gym.Id, general.Id, Secret + "-hidden");
        var kept = await SendAsync(sender, gym.Id, general.Id, "kept");

        await using (var ctx = As(sender.Id, sender.Email!, workspaceId: gym.Id))
        {
            Assert.True((await ctx.Sender.Send(new DeleteMessageCommand(general.Id, deleted.Id))).IsSuccess);
            var evt = ctx.Get<CapturingChatEventPublisher>().Events.Single();
            Assert.Equal("message.deleted", evt.Name);
            Assert.Equal($"{general.Id}|{deleted.Id}|Deleted", evt.Payload);
        }
        await using (var db = SeedDb())
            await db.Messages.IgnoreQueryFilters().Where(m => m.Id == hidden.Id).ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, MessageStatus.Hidden));

        var page = await ListAsync(reader, gym.Id, general.Id);

        Assert.Equal(3, page.Items.Count);
        Assert.Equal((ContractMessageStatus.Hidden, ""), (page.Items[1].Status, page.Items[1].Body));
        Assert.Equal((ContractMessageStatus.Deleted, ""), (page.Items[2].Status, page.Items[2].Body));
        Assert.Equal("kept", page.Items[0].Body);
        Assert.DoesNotContain("my-secret-text", JsonSerializer.Serialize(page));
        await using var check = SeedDb();
        var row = await check.Messages.IgnoreQueryFilters().SingleAsync(m => m.Id == deleted.Id);
        Assert.Equal(MessageStatus.Deleted, row.Status);
        Assert.NotNull(row.DeletedAt);
        Assert.Equal(Secret, row.Body);
    }

    /// <summary>Only the sender deletes: another member and an unknown id get 404 Message.NotFound, a second delete is fine and silent.</summary>
    [Fact]
    public async Task Only_the_sender_can_delete_their_message()
    {
        var (gym, general) = await SeedGymWithGeneralAsync();
        var sender = await SeedMemberAsync(gym.Id);
        var other = await SeedMemberAsync(gym.Id);
        var message = await SendAsync(sender, gym.Id, general.Id, "mine");

        await using (var ctx = As(other.Id, other.Email!, workspaceId: gym.Id))
        {
            Assert.Equal("Message.NotFound", (await ctx.Sender.Send(new DeleteMessageCommand(general.Id, message.Id))).Error.Code);
            Assert.Equal("Message.NotFound", (await ctx.Sender.Send(new DeleteMessageCommand(general.Id, Guid.NewGuid()))).Error.Code);
        }
        await using (var ctx = As(sender.Id, sender.Email!, workspaceId: gym.Id))
        {
            Assert.True((await ctx.Sender.Send(new DeleteMessageCommand(general.Id, message.Id))).IsSuccess);
            Assert.True((await ctx.Sender.Send(new DeleteMessageCommand(general.Id, message.Id))).IsSuccess);
            Assert.Single(ctx.Get<CapturingChatEventPublisher>().Events);
        }
        Assert.Equal(ContractMessageStatus.Deleted, (await ListAsync(other, gym.Id, general.Id)).Items.Single().Status);
    }

    /// <summary>Read keeps the time, creates my participant row on first use and raises conversation.read; mute and unmute are idempotent and show on the conversation.</summary>
    [Fact]
    public async Task Read_and_mute_are_kept_per_member()
    {
        var (gym, general) = await SeedGymWithGeneralAsync();
        var member = await SeedMemberAsync(gym.Id);
        var other = await SeedMemberAsync(gym.Id);

        await using (var ctx = As(member.Id, member.Email!, workspaceId: gym.Id))
        {
            var read = (await ctx.Sender.Send(new MarkConversationReadCommand(general.Id))).Value!;
            Assert.True(read.LastReadAt > DateTimeOffset.UtcNow.AddMinutes(-1));
            Assert.Equal("conversation.read", Assert.Single(ctx.Get<CapturingChatEventPublisher>().Events).Name);
            Assert.True((await ctx.Sender.Send(new SetConversationMuteCommand(general.Id, true))).IsSuccess);
            Assert.True((await ctx.Sender.Send(new SetConversationMuteCommand(general.Id, true))).IsSuccess);
        }
        await using (var ctx = As(member.Id, member.Email!, workspaceId: gym.Id))
            Assert.True((await ctx.Sender.Send(new GetConversationQuery(general.Id))).Value!.IsMuted);
        await using (var ctx = As(other.Id, other.Email!, workspaceId: gym.Id))
            Assert.False((await ctx.Sender.Send(new GetConversationQuery(general.Id))).Value!.IsMuted);
        await using (var ctx = As(member.Id, member.Email!, workspaceId: gym.Id))
        {
            Assert.True((await ctx.Sender.Send(new SetConversationMuteCommand(general.Id, false))).IsSuccess);
            Assert.True((await ctx.Sender.Send(new SetConversationMuteCommand(general.Id, false))).IsSuccess);
            Assert.False((await ctx.Sender.Send(new GetConversationQuery(general.Id))).Value!.IsMuted);
        }
        await using var db = SeedDb();
        Assert.Equal(1, await db.ConversationParticipants.IgnoreQueryFilters().CountAsync(p => p.ConversationId == general.Id && p.UserId == member.Id));
    }

    /// <summary>Another gym's channel is 404 for every route, and a member of gym B changes nothing in gym A.</summary>
    [Fact]
    public async Task Another_gyms_channel_is_not_found()
    {
        var (gymA, generalA) = await SeedGymWithGeneralAsync();
        var (gymB, _) = await SeedGymWithGeneralAsync();
        var memberB = await SeedMemberAsync(gymB.Id);

        await using var ctx = As(memberB.Id, memberB.Email!, workspaceId: gymB.Id);
        Assert.Equal("Conversation.NotFound", (await ctx.Sender.Send(new GetConversationQuery(generalA.Id))).Error.Code);
        Assert.Equal("Conversation.NotFound", (await ctx.Sender.Send(new GetMessagesQuery(generalA.Id, null, null))).Error.Code);
        Assert.Equal("Conversation.NotFound", (await ctx.Sender.Send(new SendMessageCommand(generalA.Id, new SendMessageRequest("hi", null)))).Error.Code);
        Assert.Equal("Conversation.NotFound", (await ctx.Sender.Send(new MarkConversationReadCommand(generalA.Id))).Error.Code);
        Assert.Equal("Conversation.NotFound", (await ctx.Sender.Send(new SetConversationMuteCommand(generalA.Id, true))).Error.Code);
        Assert.Equal("Conversation.NotFound", (await ctx.Sender.Send(new DeleteMessageCommand(generalA.Id, Guid.NewGuid()))).Error.Code);
        await using var db = SeedDb();
        Assert.Equal(0, await db.Messages.IgnoreQueryFilters().CountAsync(m => m.WorkspaceId == gymA.Id));
    }

    /// <summary>A person who is Pending, left or was rejected is refused (401 Auth.WorkspaceAccessRevoked) on every route and sends nothing.</summary>
    [Theory]
    [InlineData(MembershipStatus.Pending)]
    [InlineData(MembershipStatus.Left)]
    [InlineData(MembershipStatus.Rejected)]
    public async Task A_person_who_is_not_an_active_member_is_refused(MembershipStatus status)
    {
        var (gym, general) = await SeedGymWithGeneralAsync();
        var outsider = await SeedMemberAsync(gym.Id, status);

        await using var ctx = As(outsider.Id, outsider.Email!, workspaceId: gym.Id);
        var send = await ctx.Sender.Send(new SendMessageCommand(general.Id, new SendMessageRequest("hi", null)));
        var list = await ctx.Sender.Send(new GetMessagesQuery(general.Id, null, null));

        Assert.Equal((ErrorType.Unauthorized, ErrorType.Unauthorized), (send.Error.Type, list.Error.Type));
        Assert.Empty(ctx.Get<CapturingChatEventPublisher>().Events);
        await using var db = SeedDb();
        Assert.Equal(0, await db.Messages.IgnoreQueryFilters().CountAsync(m => m.ConversationId == general.Id));
    }

    /// <summary>A user in a Personal workspace (not a gym) gets 404 Gym.NotFound.</summary>
    [Fact]
    public async Task A_personal_workspace_is_not_a_gym()
    {
        var personal = new Workspace { Id = Guid.NewGuid(), Name = $"personal-{Uid()}", Kind = WorkspaceKind.Personal };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(personal);
            await db.SaveChangesAsync();
        }
        var user = await SeedMemberAsync(personal.Id);

        await using var ctx = As(user.Id, user.Email!, workspaceId: personal.Id);

        Assert.Equal("Gym.NotFound", (await ctx.Sender.Send(new GetConversationQuery(Guid.NewGuid()))).Error.Code);
    }

    /// <summary>With the chat feature off for the platform every route is 403 Feature.Disabled.</summary>
    [Fact]
    public async Task The_feature_switch_closes_the_chat()
    {
        var (gym, general) = await SeedGymWithGeneralAsync();
        var member = await SeedMemberAsync(gym.Id);
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymChat, false);
        try
        {
            await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
            Assert.Equal("Feature.Disabled", (await ctx.Sender.Send(new GetConversationQuery(general.Id))).Error.Code);
            Assert.Equal("Feature.Disabled", (await ctx.Sender.Send(new SendMessageCommand(general.Id, new SendMessageRequest("hi", null)))).Error.Code);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    /// <summary>A story reply is 422 Message.StoryReplyNotAllowed, an empty or over-long body is 422 Validation.Failed, and a direct chat id is 404 until direct chats exist.</summary>
    [Fact]
    public async Task Bad_input_and_direct_chats_are_refused()
    {
        var (gym, general) = await SeedGymWithGeneralAsync();
        var member = await SeedMemberAsync(gym.Id);
        var direct = new Conversation { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Type = ConversationType.Direct, DirectKey = Conversation.DirectKeyFor(member.Id, Guid.NewGuid()) };
        await using (var db = SeedDb())
        {
            db.Conversations.Add(direct);
            await db.SaveChangesAsync();
        }

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var story = await ctx.Sender.Send(new SendMessageCommand(general.Id, new SendMessageRequest("hi", Guid.NewGuid())));
        var empty = await ctx.Sender.Send(new SendMessageCommand(general.Id, new SendMessageRequest("   ", null)));
        var tooLong = await ctx.Sender.Send(new SendMessageCommand(general.Id, new SendMessageRequest(new string('x', 2001), null)));
        var exactly = await ctx.Sender.Send(new SendMessageCommand(general.Id, new SendMessageRequest(new string('x', 2000), null)));
        var badCursor = await ctx.Sender.Send(new GetMessagesQuery(general.Id, "garbage", null));

        Assert.Equal("Message.StoryReplyNotAllowed", story.Error.Code);
        Assert.Equal("Validation.Failed", empty.Error.Code);
        Assert.Equal("Validation.Failed", tooLong.Error.Code);
        Assert.True(exactly.IsSuccess);
        Assert.Equal("Validation.Failed", badCursor.Error.Code);
        Assert.Equal("Conversation.NotFound", (await ctx.Sender.Send(new GetConversationQuery(direct.Id))).Error.Code);
        Assert.Equal("Conversation.NotFound", (await ctx.Sender.Send(new SendMessageCommand(direct.Id, new SendMessageRequest("hi", null)))).Error.Code);
    }

    /// <summary>The messages of a member whose content the gym hides are left out of the list (the contract's "left with the hide choice").</summary>
    [Fact]
    public async Task Messages_of_a_member_with_hidden_content_are_left_out()
    {
        var (gym, general) = await SeedGymWithGeneralAsync();
        var gone = await SeedMemberAsync(gym.Id);
        var reader = await SeedMemberAsync(gym.Id);
        await SendAsync(gone, gym.Id, general.Id, "from the one who left");
        await SendAsync(reader, gym.Id, general.Id, "still here");
        await using (var db = SeedDb())
            await db.WorkspaceMemberships.Where(m => m.UserId == gone.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.ContentHiddenAt, DateTimeOffset.UtcNow));

        var page = await ListAsync(reader, gym.Id, general.Id);

        Assert.Equal(["still here"], page.Items.Select(m => m.Body));
    }

    /// <summary>Two requests that create the gym's General channel at once end with one channel and the same id (the unique index decides).</summary>
    [Fact]
    public async Task The_general_channel_is_created_once_even_in_a_race()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"race-{Uid()}", Kind = WorkspaceKind.Managed };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(gym);
            await db.SaveChangesAsync();
        }
        var member = await SeedMemberAsync(gym.Id);

        var ids = await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ =>
        {
            // The gym filter needs the session gym, which CallerContext sets: resolve it the way a request does.
            await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
            await ctx.Get<Application.Common.Interfaces.ICallerContextService>().GetAsync();
            return (await ctx.Get<IChatRepository>().GetOrCreateGeneralAsync(gym.Id)).Id;
        }));

        Assert.Single(ids.Distinct());
        await using var check = SeedDb();
        Assert.Equal(1, await check.Conversations.IgnoreQueryFilters().CountAsync(c => c.WorkspaceId == gym.Id));
    }
}
