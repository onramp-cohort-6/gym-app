using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Commands.DeleteMessage;
using Core.Application.Features.Chat.Commands.MarkConversationRead;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Chat.Queries.GetConversations;
using Core.Application.Features.Chat.Queries.GetMessages;
using Core.Application.Features.Chat.Queries.GetUnreadCount;
using Core.Domain.Chat;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;
using ContractMessageStatus = Core.Application.Features.Gyms.Contracts.MessageStatus;
using ContractConversationType = Core.Application.Features.Gyms.Contracts.ConversationType;

namespace Core.Test;

/// <summary>M8.2-B the chats list and the unread badge on the real database.</summary>
[Collection("Integration")]
public sealed class ConversationsListTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Secret = "private-words-5521";

    private async Task<Workspace> SeedGymAsync(WorkspaceKind kind = WorkspaceKind.Managed)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"list-{Uid()}", TimeZone = "Asia/Beirut", Kind = kind };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<Conversation> SeedGeneralAsync(Guid gymId)
    {
        var general = new Conversation { Id = Guid.NewGuid(), WorkspaceId = gymId, Type = ConversationType.GymChannel, Name = "General" };
        await using var db = SeedDb();
        db.Conversations.Add(general);
        await db.SaveChangesAsync();
        return general;
    }

    private async Task<User> SeedMemberAsync(
        Guid gymId, string first = "Sam", MembershipStatus status = MembershipStatus.Active,
        DateTimeOffset? joinedAt = null, DateTimeOffset? approvedAt = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = $"list-{Uid()}@test.local",
            PasswordHash = "x",
            IsActive = true,
            EmailVerified = true,
            FirstName = first,
            LastName = "Member",
            LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = id,
            WorkspaceId = gymId,
            RoleId = GymRoles.MemberId,
            Status = status,
            IsActive = status == MembershipStatus.Active,
            JoinedAt = joinedAt ?? DateTimeOffset.UtcNow.AddDays(-30),
            ApprovedAt = approvedAt,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Conversation> SeedDirectAsync(
        Guid gymId, User me, User partner, DateTimeOffset createdAt,
        ConversationStatus status = ConversationStatus.Open, DateTimeOffset? myLeftAt = null)
    {
        var chat = new Conversation
        {
            Id = Guid.NewGuid(),
            WorkspaceId = gymId,
            Type = ConversationType.Direct,
            Status = status,
            DirectKey = Conversation.DirectKeyFor(me.Id, partner.Id),
            CreatedAt = createdAt,
        };
        await using var db = SeedDb();
        db.Conversations.Add(chat);
        db.ConversationParticipants.AddRange(
            new ConversationParticipant { ConversationId = chat.Id, UserId = me.Id, WorkspaceId = gymId, JoinedAt = createdAt, LeftAt = myLeftAt },
            new ConversationParticipant { ConversationId = chat.Id, UserId = partner.Id, WorkspaceId = gymId, JoinedAt = createdAt });
        await db.SaveChangesAsync();
        return chat;
    }

    private async Task<Message> SeedMessageAsync(
        Guid gymId, Guid conversationId, User sender, string body, DateTimeOffset sentAt, MessageStatus status = MessageStatus.Sent)
    {
        var message = new Message
        {
            Id = Guid.NewGuid(),
            WorkspaceId = gymId,
            ConversationId = conversationId,
            SenderUserId = sender.Id,
            Body = body,
            Status = status,
            SentAt = sentAt,
            DeletedAt = status == MessageStatus.Deleted ? sentAt : null,
        };
        await using var db = SeedDb();
        db.Messages.Add(message);
        await db.SaveChangesAsync();
        return message;
    }

    private async Task<CursorPage<ConversationListItemDto>> ListAsync(
        User user, Guid gymId, ContractConversationType? type = null, string? cursor = null, int? take = null)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        var result = await ctx.Sender.Send(new GetConversationsQuery(type, cursor, take));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!;
    }

    private async Task<int> UnreadAsync(User user, Guid gymId)
    {
        await using var ctx = As(user.Id, user.Email!, workspaceId: gymId);
        var result = await ctx.Sender.Send(new GetUnreadCountQuery());
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!.Total;
    }

    /// <summary>The first page starts with General, made on first use (one channel only); asking for Direct only leaves it out.</summary>
    [Fact]
    public async Task General_is_first_and_made_on_first_use()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);

        var first = await ListAsync(member, gym.Id);
        var again = await ListAsync(member, gym.Id);
        var directOnly = await ListAsync(member, gym.Id, ContractConversationType.Direct);

        var general = Assert.Single(first.Items);
        Assert.Equal((ContractConversationType.General, "General", false, false, 0), (general.Type, general.Name, general.IsReadOnly, general.IsMuted, general.UnreadCount));
        Assert.Null(general.Partner);
        Assert.Equal(general.Id, Assert.Single(again.Items).Id);
        Assert.Empty(directOnly.Items);
        await using var db = SeedDb();
        Assert.Equal(1, await db.Conversations.IgnoreQueryFilters().CountAsync(c => c.WorkspaceId == gym.Id && c.Type == ConversationType.GymChannel));
    }

    /// <summary>
    /// Direct chats come by last activity (last message, else creation); General stays on the first page and does not count in
    /// take; the cursor walks the rest; type=General and type=Direct filter.
    /// </summary>
    [Fact]
    public async Task Direct_chats_page_by_last_activity_with_General_on_the_first_page()
    {
        var gym = await SeedGymAsync();
        await SeedGeneralAsync(gym.Id);
        var me = await SeedMemberAsync(gym.Id);
        var now = DateTimeOffset.UtcNow;
        var partners = new List<Conversation>();
        for (var i = 0; i < 3; i++)
        {
            var partner = await SeedMemberAsync(gym.Id, first: $"P{i}");
            partners.Add(await SeedDirectAsync(gym.Id, me, partner, now.AddHours(-10 + i)));
        }
        // The oldest chat gets the newest message, so it moves to the front.
        await SeedMessageAsync(gym.Id, partners[0].Id, me, "latest", now.AddMinutes(-1));

        var first = await ListAsync(me, gym.Id, take: 2);
        var second = await ListAsync(me, gym.Id, cursor: first.NextCursor, take: 2);
        var generalOnly = await ListAsync(me, gym.Id, ContractConversationType.General);
        var directOnly = await ListAsync(me, gym.Id, ContractConversationType.Direct, take: 5);

        Assert.Equal([ContractConversationType.General, ContractConversationType.Direct, ContractConversationType.Direct], first.Items.Select(i => i.Type));
        Assert.Equal([partners[0].Id, partners[2].Id], first.Items.Skip(1).Select(i => i.Id));
        Assert.NotNull(first.NextCursor);
        Assert.Equal([partners[1].Id], second.Items.Select(i => i.Id));
        Assert.Null(second.NextCursor);
        Assert.Single(generalOnly.Items);
        Assert.Equal([partners[0].Id, partners[2].Id, partners[1].Id], directOnly.Items.Select(i => i.Id));
        Assert.Equal("P0 Member", directOnly.Items[0].Partner!.DisplayName);
    }

    /// <summary>
    /// A chat whose partnership ended stays listed, read-only, with its history; only a person who left the chat no longer sees
    /// it; another gym's chat never shows.
    /// </summary>
    [Fact]
    public async Task A_read_only_chat_stays_and_a_left_chat_goes()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id);
        var partner = await SeedMemberAsync(gym.Id);
        var stranger = await SeedMemberAsync(other.Id);
        var now = DateTimeOffset.UtcNow;
        var ended = await SeedDirectAsync(gym.Id, me, partner, now.AddDays(-2), ConversationStatus.ReadOnly);
        await SeedMessageAsync(gym.Id, ended.Id, partner, "see you", now.AddDays(-1));
        var left = await SeedDirectAsync(gym.Id, me, await SeedMemberAsync(gym.Id), now.AddDays(-2), myLeftAt: now.AddDays(-1));
        var foreign = await SeedDirectAsync(other.Id, stranger, await SeedMemberAsync(other.Id), now.AddDays(-2));

        var page = await ListAsync(me, gym.Id);

        var item = Assert.Single(page.Items, i => i.Id == ended.Id);
        Assert.True(item.IsReadOnly);
        Assert.Equal("see you", item.LastMessage!.BodyPreview);
        Assert.DoesNotContain(page.Items, i => i.Id == left.Id || i.Id == foreign.Id);
    }

    /// <summary>
    /// Unread counts only messages of others, Sent, after the last read and after the person became an active member (the
    /// approval date when there is one); a deleted, hidden, own or older message never counts; reading clears it.
    /// </summary>
    [Fact]
    public async Task Unread_counts_only_what_a_member_could_have_missed()
    {
        var gym = await SeedGymAsync();
        var general = await SeedGeneralAsync(gym.Id);
        var now = DateTimeOffset.UtcNow;
        var talker = await SeedMemberAsync(gym.Id, first: "Talker");
        var newcomer = await SeedMemberAsync(gym.Id, joinedAt: now.AddDays(-20), approvedAt: now.AddHours(-1));
        var veteran = await SeedMemberAsync(gym.Id, joinedAt: now.AddDays(-20));

        await SeedMessageAsync(gym.Id, general.Id, talker, "before the approval", now.AddDays(-5));
        await SeedMessageAsync(gym.Id, general.Id, talker, "after one", now.AddMinutes(-30));
        await SeedMessageAsync(gym.Id, general.Id, talker, "after two", now.AddMinutes(-20));
        await SeedMessageAsync(gym.Id, general.Id, talker, Secret, now.AddMinutes(-15), MessageStatus.Deleted);
        await SeedMessageAsync(gym.Id, general.Id, talker, Secret, now.AddMinutes(-14), MessageStatus.Hidden);
        await SeedMessageAsync(gym.Id, general.Id, newcomer, "my own", now.AddMinutes(-10));

        var newcomerList = await ListAsync(newcomer, gym.Id);
        var newcomerBadge = await UnreadAsync(newcomer, gym.Id);
        var veteranList = await ListAsync(veteran, gym.Id);
        var veteranBadge = await UnreadAsync(veteran, gym.Id);

        Assert.Equal(2, newcomerList.Items[0].UnreadCount);
        Assert.Equal(2, newcomerBadge);
        Assert.Equal(4, veteranList.Items[0].UnreadCount);
        Assert.Equal(4, veteranBadge);

        await using (var ctx = As(veteran.Id, veteran.Email!, workspaceId: gym.Id))
            Assert.True((await ctx.Sender.Send(new MarkConversationReadCommand(general.Id))).IsSuccess);
        Assert.Equal(0, (await ListAsync(veteran, gym.Id)).Items[0].UnreadCount);
        Assert.Equal(0, await UnreadAsync(veteran, gym.Id));
    }

    /// <summary>A member who joined just now and never opened General gets 0, not 99+, from the old messages.</summary>
    [Fact]
    public async Task A_new_member_does_not_get_the_old_history_as_unread()
    {
        var gym = await SeedGymAsync();
        var general = await SeedGeneralAsync(gym.Id);
        var talker = await SeedMemberAsync(gym.Id);
        for (var i = 0; i < 120; i++)
            await SeedMessageAsync(gym.Id, general.Id, talker, $"old {i}", DateTimeOffset.UtcNow.AddHours(-2).AddSeconds(i));
        var fresh = await SeedMemberAsync(gym.Id, joinedAt: DateTimeOffset.UtcNow.AddMinutes(-5));

        Assert.Equal(0, (await ListAsync(fresh, gym.Id)).Items[0].UnreadCount);
        Assert.Equal(0, await UnreadAsync(fresh, gym.Id));
    }

    /// <summary>
    /// A person who left and joined again has a new row, so nothing sent before it is unread, even though the old row was
    /// never marked read; only what is sent after the re-join counts.
    /// </summary>
    [Fact]
    public async Task A_re_joined_member_does_not_get_messages_from_before_the_re_join_as_unread()
    {
        var gym = await SeedGymAsync();
        var general = await SeedGeneralAsync(gym.Id);
        var talker = await SeedMemberAsync(gym.Id, first: "Talker");
        var rejoiner = await SeedMemberAsync(gym.Id, first: "Rejoiner");
        var now = DateTimeOffset.UtcNow;

        await SeedMessageAsync(gym.Id, general.Id, talker, "during the first stay", now.AddMinutes(-40));
        await LeaveAsync(gym.Id, rejoiner, leftAt: now.AddMinutes(-30), hiddenAt: null);
        await SeedMessageAsync(gym.Id, general.Id, talker, "while away", now.AddMinutes(-20));
        await RejoinAsync(gym.Id, rejoiner, now.AddMinutes(-10));

        Assert.Equal(0, (await ListAsync(rejoiner, gym.Id)).Items[0].UnreadCount);
        Assert.Equal(0, await UnreadAsync(rejoiner, gym.Id));

        await SeedMessageAsync(gym.Id, general.Id, talker, "after the re-join", now.AddMinutes(-5));

        Assert.Equal(1, (await ListAsync(rejoiner, gym.Id)).Items[0].UnreadCount);
        Assert.Equal(1, await UnreadAsync(rejoiner, gym.Id));
    }

    /// <summary>A conversation with 120 unread messages shows 99 and the badge is 99 even with another chat on top.</summary>
    [Fact]
    public async Task Unread_is_capped_at_99()
    {
        var gym = await SeedGymAsync();
        var general = await SeedGeneralAsync(gym.Id);
        var me = await SeedMemberAsync(gym.Id);
        var talker = await SeedMemberAsync(gym.Id);
        var direct = await SeedDirectAsync(gym.Id, me, talker, DateTimeOffset.UtcNow.AddDays(-2));
        var start = DateTimeOffset.UtcNow.AddHours(-3);
        await using (var db = SeedDb())
        {
            db.Messages.AddRange(Enumerable.Range(0, 120).Select(i => new Message
            {
                Id = Guid.NewGuid(),
                WorkspaceId = gym.Id,
                ConversationId = general.Id,
                SenderUserId = talker.Id,
                Body = $"m{i}",
                SentAt = start.AddSeconds(i),
            }));
            db.Messages.AddRange(Enumerable.Range(0, 5).Select(i => new Message
            {
                Id = Guid.NewGuid(),
                WorkspaceId = gym.Id,
                ConversationId = direct.Id,
                SenderUserId = talker.Id,
                Body = $"d{i}",
                SentAt = start.AddMinutes(i),
            }));
            await db.SaveChangesAsync();
        }

        var page = await ListAsync(me, gym.Id);

        Assert.Equal(99, page.Items.Single(i => i.Id == general.Id).UnreadCount);
        Assert.Equal(5, page.Items.Single(i => i.Id == direct.Id).UnreadCount);
        Assert.Equal(99, await UnreadAsync(me, gym.Id));
    }

    /// <summary>
    /// The last-message preview shows the first 80 characters of a Sent message and nothing at all of a deleted or hidden one:
    /// the text is not in the JSON either.
    /// </summary>
    [Fact]
    public async Task The_preview_never_shows_a_deleted_or_hidden_text()
    {
        var gym = await SeedGymAsync();
        var general = await SeedGeneralAsync(gym.Id);
        var me = await SeedMemberAsync(gym.Id);
        var talker = await SeedMemberAsync(gym.Id, first: "Talker");
        var partner = await SeedMemberAsync(gym.Id, first: "Pat");
        var hiddenChat = await SeedDirectAsync(gym.Id, me, partner, DateTimeOffset.UtcNow.AddDays(-2));
        var now = DateTimeOffset.UtcNow;
        var spoken = await SeedMessageAsync(gym.Id, general.Id, talker, Secret, now.AddMinutes(-3));
        await SeedMessageAsync(gym.Id, hiddenChat.Id, partner, Secret + " hidden", now.AddMinutes(-2), MessageStatus.Hidden);

        await using (var ctx = As(talker.Id, talker.Email!, workspaceId: gym.Id))
            Assert.True((await ctx.Sender.Send(new DeleteMessageCommand(general.Id, spoken.Id))).IsSuccess);
        var longText = new string('x', 200);
        var other = await SeedDirectAsync(gym.Id, me, await SeedMemberAsync(gym.Id), now.AddDays(-3));
        await SeedMessageAsync(gym.Id, other.Id, me, longText, now.AddMinutes(-1));

        var page = await ListAsync(me, gym.Id);

        var generalItem = page.Items.Single(i => i.Id == general.Id);
        var hiddenItem = page.Items.Single(i => i.Id == hiddenChat.Id);
        Assert.Equal((string.Empty, ContractMessageStatus.Deleted, "Talker Member"), (generalItem.LastMessage!.BodyPreview, generalItem.LastMessage.Status, generalItem.LastMessage.SenderName));
        Assert.Equal((string.Empty, ContractMessageStatus.Hidden), (hiddenItem.LastMessage!.BodyPreview, hiddenItem.LastMessage.Status));
        Assert.Equal(80, page.Items.Single(i => i.Id == other.Id).LastMessage!.BodyPreview.Length);
        Assert.DoesNotContain(Secret, JsonSerializer.Serialize(page));
    }

    /// <summary>The list and the badge answer 401 to a Pending person, 404 Gym.NotFound in a Personal workspace, and 403 with the feature off.</summary>
    [Fact]
    public async Task Only_active_members_of_a_gym_with_the_chat_on_can_list()
    {
        var gym = await SeedGymAsync();
        var personal = await SeedGymAsync(WorkspaceKind.Personal);
        var pending = await SeedMemberAsync(gym.Id, status: MembershipStatus.Pending);
        var solo = await SeedMemberAsync(personal.Id);
        var member = await SeedMemberAsync(gym.Id);

        await using (var ctx = As(pending.Id, pending.Email!, workspaceId: gym.Id))
        {
            Assert.Equal(ErrorType.Unauthorized, (await ctx.Sender.Send(new GetConversationsQuery(null, null, null))).Error.Type);
            Assert.Equal(ErrorType.Unauthorized, (await ctx.Sender.Send(new GetUnreadCountQuery())).Error.Type);
        }
        await using (var ctx = As(solo.Id, solo.Email!, workspaceId: personal.Id))
        {
            Assert.Equal("Gym.NotFound", (await ctx.Sender.Send(new GetConversationsQuery(null, null, null))).Error.Code);
            Assert.Equal("Gym.NotFound", (await ctx.Sender.Send(new GetUnreadCountQuery())).Error.Code);
        }
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymChat, false);
        try
        {
            await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
            Assert.Equal("Feature.Disabled", (await ctx.Sender.Send(new GetConversationsQuery(null, null, null))).Error.Code);
            Assert.Equal("Feature.Disabled", (await ctx.Sender.Send(new GetUnreadCountQuery())).Error.Code);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    /// <summary>A bad cursor is 422 Validation.Failed; a take outside 1 to 50 is clamped like the messages route (0 or less = 20, more than 50 = 50).</summary>
    [Fact]
    public async Task A_bad_cursor_is_a_validation_error_and_take_is_clamped()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        Assert.Equal("Validation.Failed", (await ctx.Sender.Send(new GetConversationsQuery(null, "garbage", null))).Error.Code);
        Assert.True((await ctx.Sender.Send(new GetConversationsQuery(null, null, 0))).IsSuccess);
        Assert.True((await ctx.Sender.Send(new GetConversationsQuery(null, null, 51))).IsSuccess);
    }

    /// <summary>The list sends the same number of SQL statements for 1 chat as for 8 (no query per chat).</summary>
    [Fact]
    public async Task The_list_sends_the_same_number_of_statements_for_one_chat_or_eight()
    {
        var gym = await SeedGymAsync();
        await SeedGeneralAsync(gym.Id);
        var me = await SeedMemberAsync(gym.Id);
        var now = DateTimeOffset.UtcNow;
        await ListAsync(me, gym.Id); // makes my General participant row, so both counts are the steady state

        async Task AddChatAsync(int i)
        {
            var partner = await SeedMemberAsync(gym.Id, first: $"C{i}");
            var chat = await SeedDirectAsync(gym.Id, me, partner, now.AddHours(-i - 1));
            await SeedMessageAsync(gym.Id, chat.Id, partner, $"hi {i}", now.AddMinutes(-i));
        }

        async Task<int> CountAsync()
        {
            SqlCounter = new SqlCommandCounter();
            await ListAsync(me, gym.Id);
            await UnreadAsync(me, gym.Id);
            var count = SqlCounter.Count;
            SqlCounter = null;
            return count;
        }

        await AddChatAsync(0);
        var withOne = await CountAsync();
        for (var i = 1; i < 8; i++)
            await AddChatAsync(i);
        var withEight = await CountAsync();

        Assert.Equal(9, (await ListAsync(me, gym.Id)).Items.Count);
        Assert.True(withOne > 0);
        Assert.Equal(withOne, withEight);
    }

    /// <summary>
    /// Walking every page of 7 Direct chats, three of them with the SAME last activity, shows each chat exactly once (the id breaks
    /// the tie), and General is on page one only.
    /// </summary>
    [Fact]
    public async Task Later_pages_of_direct_chats_repeat_nothing_and_miss_nothing()
    {
        var gym = await SeedGymAsync();
        var general = await SeedGeneralAsync(gym.Id);
        var me = await SeedMemberAsync(gym.Id);
        var same = DateTimeOffset.UtcNow.AddHours(-5);
        var all = new List<Guid>();
        for (var i = 0; i < 7; i++)
        {
            var partner = await SeedMemberAsync(gym.Id, first: $"D{i}");
            // Three chats share one creation time and have no message; the others differ.
            all.Add((await SeedDirectAsync(gym.Id, me, partner, i < 3 ? same : same.AddMinutes(-i))).Id);
        }

        var seen = new List<Guid>();
        string? cursor = null;
        var pages = 0;
        do
        {
            var page = await ListAsync(me, gym.Id, cursor: cursor, take: 2);
            pages++;
            if (pages > 1)
                Assert.DoesNotContain(page.Items, i => i.Id == general.Id);
            seen.AddRange(page.Items.Where(i => i.Type == ContractConversationType.Direct).Select(i => i.Id));
            cursor = page.NextCursor;
        }
        while (cursor is not null && pages < 10);

        Assert.Equal(4, pages);
        Assert.Equal(7, seen.Count);
        Assert.Equal(all.Order(), seen.Order());
        Assert.Equal(seen.Count, seen.Distinct().Count());
    }

    /// <summary>
    /// A muted chat keeps its own unread count in the list but leaves the total of the tab badge; unmuting brings it back.
    /// </summary>
    [Fact]
    public async Task A_muted_chat_keeps_its_own_count_but_leaves_the_total()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id);
        var loud = await SeedMemberAsync(gym.Id, first: "Loud");
        var quiet = await SeedMemberAsync(gym.Id, first: "Quiet");
        var now = DateTimeOffset.UtcNow;
        var loudChat = await SeedDirectAsync(gym.Id, me, loud, now.AddDays(-2));
        var quietChat = await SeedDirectAsync(gym.Id, me, quiet, now.AddDays(-2));
        for (var i = 0; i < 2; i++) await SeedMessageAsync(gym.Id, loudChat.Id, loud, $"loud {i}", now.AddMinutes(-30 + i));
        for (var i = 0; i < 3; i++) await SeedMessageAsync(gym.Id, quietChat.Id, quiet, $"quiet {i}", now.AddMinutes(-20 + i));

        async Task SetMutedAsync(bool muted)
        {
            await using var db = SeedDb();
            await db.ConversationParticipants.IgnoreQueryFilters().Where(p => p.ConversationId == quietChat.Id && p.UserId == me.Id)
                .ExecuteUpdateAsync(u => u.SetProperty(p => p.IsMuted, muted));
        }

        await SetMutedAsync(true);
        var list = await ListAsync(me, gym.Id);
        var muted = list.Items.Single(i => i.Id == quietChat.Id);
        Assert.True(muted.IsMuted);
        Assert.Equal(3, muted.UnreadCount);
        Assert.Equal(2, list.Items.Single(i => i.Id == loudChat.Id).UnreadCount);
        Assert.Equal(2, await UnreadAsync(me, gym.Id));

        await SetMutedAsync(false);
        Assert.Equal(5, await UnreadAsync(me, gym.Id));
    }

    /// <summary>
    /// Leave with the content hidden, join again, send: what was sent before the member left stays hidden (list preview,
    /// messages route, unread count) and what is sent after the re-join is visible. The cutoff is the leave time, so a later
    /// change of the hide date on the old row (the staff side of the choice) cannot hide or show anything else.
    /// </summary>
    [Fact]
    public async Task Only_messages_sent_before_the_leave_stay_hidden_after_a_re_join()
    {
        var gym = await SeedGymAsync();
        var general = await SeedGeneralAsync(gym.Id);
        var viewer = await SeedMemberAsync(gym.Id, first: "Viewer");
        var other = await SeedMemberAsync(gym.Id, first: "Other");
        var rejoiner = await SeedMemberAsync(gym.Id, first: "Rejoiner");
        var now = DateTimeOffset.UtcNow;

        await SeedMessageAsync(gym.Id, general.Id, other, "visible words", now.AddMinutes(-40));
        await SeedMessageAsync(gym.Id, general.Id, rejoiner, Secret + " old", now.AddMinutes(-30));
        var oldRow = await LeaveAsync(gym.Id, rejoiner, leftAt: now.AddMinutes(-25), hiddenAt: now.AddMinutes(-24));
        await RejoinAsync(gym.Id, rejoiner, now.AddMinutes(-10));
        await SeedMessageAsync(gym.Id, general.Id, rejoiner, "back again", now.AddMinutes(-5));

        await AssertVisibleAsync(viewer, gym.Id, general.Id, ["visible words", "back again"], unread: 2);

        // The staff choice is toggled much later on the old row: the cutoff stays the leave time.
        await using (var db = SeedDb())
            await db.WorkspaceMemberships.Where(m => m.Id == oldRow).ExecuteUpdateAsync(u => u.SetProperty(m => m.ContentHiddenAt, now));
        await AssertVisibleAsync(viewer, gym.Id, general.Id, ["visible words", "back again"], unread: 2);
    }

    /// <summary>
    /// Leaving twice: the first leave hid the content, the second keeps it. Messages from before the first leave stay hidden,
    /// the ones from the second stint stay visible. When the second leave hides too, both stints are hidden.
    /// </summary>
    [Fact]
    public async Task Leaving_twice_hides_each_stint_by_its_own_choice()
    {
        var gym = await SeedGymAsync();
        var general = await SeedGeneralAsync(gym.Id);
        var viewer = await SeedMemberAsync(gym.Id, first: "Viewer");
        var twice = await SeedMemberAsync(gym.Id, first: "Twice");
        var now = DateTimeOffset.UtcNow;

        await SeedMessageAsync(gym.Id, general.Id, twice, "first stint", now.AddMinutes(-60));
        await LeaveAsync(gym.Id, twice, leftAt: now.AddMinutes(-50), hiddenAt: now.AddMinutes(-49));
        await RejoinAsync(gym.Id, twice, now.AddMinutes(-40));
        await SeedMessageAsync(gym.Id, general.Id, twice, "second stint", now.AddMinutes(-30));
        var secondRow = await LeaveAsync(gym.Id, twice, leftAt: now.AddMinutes(-20), hiddenAt: null);

        await AssertVisibleAsync(viewer, gym.Id, general.Id, ["second stint"], unread: 1);

        // The second leave hides as well: both stints are hidden.
        await using (var db = SeedDb())
            await db.WorkspaceMemberships.Where(m => m.Id == secondRow).ExecuteUpdateAsync(u => u.SetProperty(m => m.ContentHiddenAt, now.AddMinutes(-19)));
        await AssertVisibleAsync(viewer, gym.Id, general.Id, [], unread: 0);
    }

    /// <summary>
    /// Kept first, hidden second: the first stay was kept, the member joined again, sent, and left with the content hidden.
    /// The second stay is hidden and the first stays visible (list preview, messages route, unread count); the same for the last-message preview.
    /// </summary>
    [Fact]
    public async Task A_later_hide_does_not_hide_the_earlier_stay_that_was_kept()
    {
        var gym = await SeedGymAsync();
        var general = await SeedGeneralAsync(gym.Id);
        var viewer = await SeedMemberAsync(gym.Id, first: "Viewer");
        var twice = await SeedMemberAsync(gym.Id, first: "Twice");
        var now = DateTimeOffset.UtcNow;

        await SeedMessageAsync(gym.Id, general.Id, twice, "first stint kept", now.AddMinutes(-60));
        await LeaveAsync(gym.Id, twice, leftAt: now.AddMinutes(-50), hiddenAt: null);
        await RejoinAsync(gym.Id, twice, now.AddMinutes(-40));
        await SeedMessageAsync(gym.Id, general.Id, twice, Secret + " second", now.AddMinutes(-30));
        await LeaveAsync(gym.Id, twice, leftAt: now.AddMinutes(-20), hiddenAt: now.AddMinutes(-19));

        await AssertVisibleAsync(viewer, gym.Id, general.Id, ["first stint kept"], unread: 1);
    }

    /// <summary>The Active membership row of a user becomes a Left row at <paramref name="leftAt"/> (hidden at <paramref name="hiddenAt"/>, or kept when null).</summary>
    private async Task<Guid> LeaveAsync(
        Guid gymId, User user, DateTimeOffset leftAt, DateTimeOffset? hiddenAt)
    {
        await using var db = SeedDb();
        var row = await db.WorkspaceMemberships
            .Where(m => m.UserId == user.Id && m.WorkspaceId == gymId && m.Status == MembershipStatus.Active)
            .OrderByDescending(m => m.JoinedAt).FirstAsync();
        row.Status = MembershipStatus.Left;
        row.IsActive = false;
        row.LeftAt = leftAt;
        row.ContentHiddenAt = hiddenAt;
        await db.SaveChangesAsync();
        return row.Id;
    }

    private async Task RejoinAsync(Guid gymId, User user, DateTimeOffset joinedAt)
    {
        await using var db = SeedDb();
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            WorkspaceId = gymId,
            RoleId = GymRoles.MemberId,
            Status = MembershipStatus.Active,
            IsActive = true,
            JoinedAt = joinedAt,
        });
        await db.SaveChangesAsync();
    }

    /// <summary>What the viewer sees of the channel: the text in the messages route and in the preview, and the unread count.</summary>
    private async Task AssertVisibleAsync(User viewer, Guid gymId, Guid conversationId, string[] bodies, int unread)
    {
        var list = await ListAsync(viewer, gymId);
        var item = Assert.Single(list.Items);
        Assert.Equal(unread, item.UnreadCount);
        Assert.Equal(unread, await UnreadAsync(viewer, gymId));

        await using var ctx = As(viewer.Id, viewer.Email!, workspaceId: gymId);
        var messages = await ctx.Sender.Send(new GetMessagesQuery(conversationId, null, null));
        Assert.True(messages.IsSuccess, messages.Error.Code);
        Assert.Equal(bodies.Order(), messages.Value!.Items.Select(i => i.Body).Order());
        Assert.DoesNotContain(Secret, System.Text.Json.JsonSerializer.Serialize(messages.Value));
        if (bodies.Length > 0)
            Assert.Contains(item.LastMessage!.BodyPreview, bodies);
        else
            Assert.Null(item.LastMessage);
    }
}
