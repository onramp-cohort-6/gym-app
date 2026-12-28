using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Chat.Commands.DeleteMessage;
using Core.Application.Features.Chat.Commands.HideMessage;
using Core.Application.Features.Chat.Commands.RestoreMessage;
using Core.Application.Features.Chat.Commands.SendMessage;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Chat.Queries.GetMessages;
using Core.Domain.Chat;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;
using ContractMessageStatus = Core.Application.Features.Gyms.Contracts.MessageStatus;

namespace Core.Test;

/// <summary>M8.7-B staff hide and restore a General channel message: the status, the empty body, the event, the log and the rules.</summary>
[Collection("Integration")]
public sealed class MessageModerationTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Secret = "staff-removed-text-5521";

    private async Task<(Workspace Gym, Conversation General)> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"mod-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        var general = new Conversation { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Type = ConversationType.GymChannel, Name = "General" };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        db.Conversations.Add(general);
        await db.SaveChangesAsync();
        return (gym, general);
    }

    private async Task<User> SeedPersonAsync(Guid gymId, Guid roleId)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"mod-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = "Pat", LastName = "Person", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = roleId, Status = MembershipStatus.Active,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow.AddDays(-3),
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Guid> SendAsync(User user, Guid gymId, Guid conversationId, string body)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        var result = await ctx.Sender.Send(new SendMessageCommand(conversationId, new SendMessageRequest(body, null)));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!.Id;
    }

    private async Task<ChatMessageDto> ReadAsync(User reader, Guid gymId, Guid conversationId, Guid messageId)
    {
        await using var ctx = As(reader.Id, reader.Email!, workspaceId: gymId);
        var page = (await ctx.Sender.Send(new GetMessagesQuery(conversationId, null, null))).Value!;
        return page.Items.Single(m => m.Id == messageId);
    }

    private async Task<MessageStatus> StoredStatusAsync(Guid messageId)
    {
        await using var db = SeedDb();
        return await db.Messages.IgnoreQueryFilters().Where(m => m.Id == messageId).Select(m => m.Status).SingleAsync();
    }

    /// <summary>Hide keeps the place with an empty body for everyone, sends one event, logs the reason without the text; restore brings the text back.</summary>
    [Fact]
    public async Task Staff_hide_and_restore_a_message()
    {
        var (gym, general) = await SeedGymAsync();
        var sender = await SeedPersonAsync(gym.Id, GymRoles.MemberId);
        var staff = await SeedPersonAsync(gym.Id, GymRoles.ManagerId);
        var messageId = await SendAsync(sender, gym.Id, general.Id, Secret);

        await using (var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id))
        {
            var hidden = await ctx.Sender.Send(new HideMessageCommand(messageId, "  off-topic link  "));
            Assert.Equal((true, ContractMessageStatus.Hidden), (hidden.IsSuccess, hidden.Value!.Status));
            Assert.Equal(("message.deleted", gym.Id, $"{general.Id}|{messageId}|Hidden"), ctx.Get<CapturingChatEventPublisher>().Events.Single());
        }

        var shown = await ReadAsync(sender, gym.Id, general.Id, messageId);
        Assert.Equal((ContractMessageStatus.Hidden, ""), (shown.Status, shown.Body));
        await using (var db = SeedDb())
        {
            var log = await db.ActivityLogs.SingleAsync(a => a.EntityId == messageId && a.Action == "Hidden");
            Assert.Equal(staff.Id, log.UserId);
            Assert.Contains("off-topic link", log.Metadata);
            Assert.DoesNotContain(Secret, log.Metadata);
        }

        await using (var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id))
        {
            var restored = await ctx.Sender.Send(new RestoreMessageCommand(messageId));
            Assert.Equal((true, ContractMessageStatus.Sent), (restored.IsSuccess, restored.Value!.Status));
            Assert.Equal(("message.deleted", gym.Id, $"{general.Id}|{messageId}|Sent"), ctx.Get<CapturingChatEventPublisher>().Events.Single());
        }
        var back = await ReadAsync(sender, gym.Id, general.Id, messageId);
        Assert.Equal((ContractMessageStatus.Sent, Secret), (back.Status, back.Body));
    }

    /// <summary>Hiding twice and restoring a message that is not hidden change nothing and send no second event.</summary>
    [Fact]
    public async Task Hide_and_restore_are_idempotent()
    {
        var (gym, general) = await SeedGymAsync();
        var sender = await SeedPersonAsync(gym.Id, GymRoles.MemberId);
        var staff = await SeedPersonAsync(gym.Id, GymRoles.ManagerId);
        var messageId = await SendAsync(sender, gym.Id, general.Id, "hello");

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        var untouched = await ctx.Sender.Send(new RestoreMessageCommand(messageId));
        Assert.Equal(ContractMessageStatus.Sent, untouched.Value!.Status);
        Assert.Empty(ctx.Get<CapturingChatEventPublisher>().Events);

        await ctx.Sender.Send(new HideMessageCommand(messageId, "spam"));
        var again = await ctx.Sender.Send(new HideMessageCommand(messageId, "spam"));
        Assert.Equal((true, ContractMessageStatus.Hidden), (again.IsSuccess, again.Value!.Status));
        Assert.Single(ctx.Get<CapturingChatEventPublisher>().Events);
    }

    /// <summary>
    /// A restore and a sender delete that both read the hidden message before either writes: whichever writes first, the
    /// message ends Deleted, so the removed text never comes back.
    /// </summary>
    [Fact]
    public async Task A_restore_and_a_sender_delete_at_the_same_moment_leave_the_message_deleted()
    {
        var (gym, general) = await SeedGymAsync();
        var sender = await SeedPersonAsync(gym.Id, GymRoles.MemberId);
        var staff = await SeedPersonAsync(gym.Id, GymRoles.ManagerId);
        var messageId = await SendAsync(sender, gym.Id, general.Id, Secret);
        await using (var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id))
            await ctx.Sender.Send(new HideMessageCommand(messageId, "spam"));

        // Hold the row so both commands read it as Hidden and then queue on their writes.
        await using var holder = SeedDb();
        await using var tx = await holder.Database.BeginTransactionAsync();
        await holder.Database.ExecuteSqlAsync($"SELECT \"Id\" FROM \"Messages\" WHERE \"Id\" = {messageId} FOR UPDATE");

        var restore = Task.Run(async () =>
        {
            await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
            return (await ctx.Sender.Send(new RestoreMessageCommand(messageId))).IsSuccess;
        });
        var delete = Task.Run(async () =>
        {
            await using var ctx = As(sender.Id, sender.Email!, workspaceId: gym.Id);
            return (await ctx.Sender.Send(new DeleteMessageCommand(general.Id, messageId))).IsSuccess;
        });

        await using (var watcher = SeedDb())
        {
            var queued = 0;
            for (var i = 0; i < 150 && queued < 2; i++)
            {
                queued = await watcher.Database.SqlQuery<int>(
                    $"SELECT count(*)::int AS \"Value\" FROM pg_stat_activity WHERE wait_event_type = 'Lock' AND query LIKE '%Messages%'").SingleAsync();
                if (queued < 2) await Task.Delay(100);
            }

            Assert.Equal(2, queued);
        }

        await tx.CommitAsync();
        Assert.True(await restore);
        Assert.True(await delete);

        Assert.Equal(MessageStatus.Deleted, await StoredStatusAsync(messageId));
        var shown = await ReadAsync(staff, gym.Id, general.Id, messageId);
        Assert.Equal((ContractMessageStatus.Deleted, ""), (shown.Status, shown.Body));
    }

    /// <summary>A message the sender deleted stays Deleted on hide and on restore, and the answer carries the real status.</summary>
    [Fact]
    public async Task A_deleted_message_stays_deleted()
    {
        var (gym, general) = await SeedGymAsync();
        var sender = await SeedPersonAsync(gym.Id, GymRoles.MemberId);
        var staff = await SeedPersonAsync(gym.Id, GymRoles.ManagerId);
        var messageId = await SendAsync(sender, gym.Id, general.Id, Secret);
        await using (var ctx = As(sender.Id, sender.Email!, workspaceId: gym.Id))
            Assert.True((await ctx.Sender.Send(new DeleteMessageCommand(general.Id, messageId))).IsSuccess);

        await using (var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id))
        {
            Assert.Equal(ContractMessageStatus.Deleted, (await ctx.Sender.Send(new HideMessageCommand(messageId, "spam"))).Value!.Status);
            Assert.Equal(ContractMessageStatus.Deleted, (await ctx.Sender.Send(new RestoreMessageCommand(messageId))).Value!.Status);
            Assert.Empty(ctx.Get<CapturingChatEventPublisher>().Events);
        }

        Assert.Equal(MessageStatus.Deleted, await StoredStatusAsync(messageId));
    }

    /// <summary>
    /// Hide, then the sender deletes (they missed the hide), then restore: the delete is recorded while the message stays
    /// Hidden for everyone, and the restore goes to Deleted, so the text never comes back. Deleting twice is fine, and a hide
    /// that lands after a delete (same outcome in the database: Hidden with DeletedAt set) restores to Deleted too.
    /// </summary>
    [Fact]
    public async Task Hide_then_sender_delete_then_restore_never_brings_the_text_back()
    {
        var (gym, general) = await SeedGymAsync();
        var sender = await SeedPersonAsync(gym.Id, GymRoles.MemberId);
        var staff = await SeedPersonAsync(gym.Id, GymRoles.ManagerId);
        var messageId = await SendAsync(sender, gym.Id, general.Id, Secret);
        await using (var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id))
            Assert.True((await ctx.Sender.Send(new HideMessageCommand(messageId, "spam"))).IsSuccess);

        for (var i = 0; i < 2; i++)
            await using (var ctx = As(sender.Id, sender.Email!, workspaceId: gym.Id))
                Assert.True((await ctx.Sender.Send(new DeleteMessageCommand(general.Id, messageId))).IsSuccess);

        await using (var db = SeedDb())
        {
            var row = await db.Messages.IgnoreQueryFilters().SingleAsync(m => m.Id == messageId);
            Assert.Equal(MessageStatus.Hidden, row.Status);
            Assert.NotNull(row.DeletedAt);
        }

        await using (var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id))
        {
            var restored = await ctx.Sender.Send(new RestoreMessageCommand(messageId));
            Assert.Equal((true, ContractMessageStatus.Deleted), (restored.IsSuccess, restored.Value!.Status));
            Assert.Equal(("message.deleted", gym.Id, $"{general.Id}|{messageId}|Deleted"), ctx.Get<CapturingChatEventPublisher>().Events.Single());
        }
        var after = await ReadAsync(sender, gym.Id, general.Id, messageId);
        Assert.Equal((ContractMessageStatus.Deleted, ""), (after.Status, after.Body));
        Assert.Equal(MessageStatus.Deleted, await StoredStatusAsync(messageId));
    }

    /// <summary>A direct message is 422 Message.NotModeratable, an unknown id and another gym's message are 404 Message.NotFound, and a blank reason is refused.</summary>
    [Fact]
    public async Task Only_a_general_message_of_this_gym_can_be_moderated()
    {
        var (gym, _) = await SeedGymAsync();
        var (otherGym, otherGeneral) = await SeedGymAsync();
        var staff = await SeedPersonAsync(gym.Id, GymRoles.ManagerId);
        var otherSender = await SeedPersonAsync(otherGym.Id, GymRoles.MemberId);
        var otherMessage = await SendAsync(otherSender, otherGym.Id, otherGeneral.Id, "elsewhere");
        var direct = new Conversation
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, Type = ConversationType.Direct, DirectKey = Conversation.DirectKeyFor(staff.Id, otherSender.Id),
        };
        var directMessage = new Message
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, ConversationId = direct.Id, SenderUserId = staff.Id, Body = "private",
            Status = MessageStatus.Sent, SentAt = DateTimeOffset.UtcNow,
        };
        await using (var db = SeedDb())
        {
            db.Conversations.Add(direct);
            db.Messages.Add(directMessage);
            await db.SaveChangesAsync();
        }

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        Assert.Equal("Message.NotModeratable", (await ctx.Sender.Send(new HideMessageCommand(directMessage.Id, "x"))).Error.Code);
        Assert.Equal("Message.NotFound", (await ctx.Sender.Send(new HideMessageCommand(otherMessage, "x"))).Error.Code);
        Assert.Equal("Message.NotFound", (await ctx.Sender.Send(new RestoreMessageCommand(Guid.NewGuid()))).Error.Code);
        Assert.False((await ctx.Sender.Send(new HideMessageCommand(directMessage.Id, "   "))).IsSuccess);
        Assert.Equal(MessageStatus.Sent, await StoredStatusAsync(directMessage.Id));
        Assert.Equal(MessageStatus.Sent, await StoredStatusAsync(otherMessage));
    }

    /// <summary>Over the real API: a plain member is refused 403, staff with moderation.manage get 200 and the Hidden status.</summary>
    [Fact]
    public async Task The_routes_need_the_moderation_permission()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gym, general) = await SeedGymAsync();
        var member = await SeedPersonAsync(gym.Id, GymRoles.MemberId);
        var staff = await SeedPersonAsync(gym.Id, GymRoles.ManagerId);
        var messageId = await SendAsync(member, gym.Id, general.Id, "hello");

        async Task<HttpResponseMessage> HideAsync(User user)
        {
            string token;
            await using (var ctx = AsAnon())
            {
                var loaded = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(user.Id) ?? throw new InvalidOperationException("user missing");
                token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(loaded, gym.Id)).AccessToken;
            }
            var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/moderation/messages/{messageId}/hide")
            {
                Content = JsonContent.Create(new { reason = "spam" }),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return await api.Client.SendAsync(request);
        }

        Assert.Equal(HttpStatusCode.Forbidden, (await HideAsync(member)).StatusCode);
        Assert.Equal(MessageStatus.Sent, await StoredStatusAsync(messageId));

        var ok = await HideAsync(staff);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var body = JsonDocument.Parse(await ok.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("Hidden", body.GetProperty("payload").GetProperty("status").GetString());
        Assert.Equal(MessageStatus.Hidden, await StoredStatusAsync(messageId));
    }
}
