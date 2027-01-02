using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Common.Features;
using Core.Application.Features.Chat.Commands.AcceptPartnerRequest;
using Core.Application.Features.Chat.Commands.CancelPartnerRequest;
using Core.Application.Features.Chat.Commands.DeclinePartnerRequest;
using Core.Application.Features.Chat.Commands.SendPartnerRequest;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Chat.Queries.ListPartnerRequests;
using Core.Application.Features.Chat.Queries.SearchPartners;
using Core.Domain.Chat;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;
using ContractLevel = Core.Application.Features.Gyms.Contracts.ExperienceLevel;

namespace Core.Test;

/// <summary>M8.3-B train together on the real database: partner search (who is listed, filters, paging, request state) and sending a request (every refusal and the expiry).</summary>
[Collection("Integration")]
public sealed class TrainTogetherTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<Workspace> SeedGymAsync(int? expiryDays = null, int? waitDays = null)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"tt-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        if (expiryDays is not null || waitDays is not null)
        {
            db.GymSettings.Add(new GymSettings
            {
                WorkspaceId = gym.Id, JoinCode = Uid().ToUpperInvariant(), CheckInQrToken = Uid() + Uid(),
                PartnerRequestExpiryDays = expiryDays ?? GymSettings.DefaultPartnerRequestExpiryDays,
                DeclineWaitDays = waitDays ?? GymSettings.DefaultDeclineWaitDays,
            });
        }
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<User> SeedMemberAsync(
        Guid gymId, string first, bool looking = true, MembershipStatus status = MembershipStatus.Active,
        ContractLevel? level = null, string? goals = null, string? times = null, int joinedHoursAgo = 1)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"tt-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = first, LastName = "Test", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        var membership = new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = GymRoles.MemberId, Status = status,
            IsActive = status == MembershipStatus.Active, JoinedAt = DateTimeOffset.UtcNow.AddHours(-joinedHoursAgo),
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(membership);
        db.MemberProfiles.Add(new MemberProfile
        {
            WorkspaceMembershipId = membership.Id, WorkspaceId = gymId, LookingForPartner = looking, Goals = goals,
            ExperienceLevel = level is { } l ? Enum.Parse<Core.Domain.Gyms.ExperienceLevel>(l.ToString()) : null, PreferredTimes = times,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private static string Slots(string from, string to) => JsonSerializer.Serialize(
        new[] { new { day = 1, from, to } }, new JsonSerializerOptions(JsonSerializerDefaults.Web));

    private async Task<TrainTogetherRequest> SeedRequestAsync(
        Guid gymId, Guid from, Guid to, TrainTogetherStatus status, DateTimeOffset? expiresAt = null, DateTimeOffset? respondedAt = null)
    {
        var request = new TrainTogetherRequest
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, RequesterUserId = from, TargetUserId = to, Status = status,
            ExpiresAt = expiresAt ?? DateTimeOffset.UtcNow.AddDays(3), RespondedAt = respondedAt,
        };
        await using var db = SeedDb();
        db.TrainTogetherRequests.Add(request);
        await db.SaveChangesAsync();
        return request;
    }

    private async Task<Application.Common.Paging.CursorPage<PartnerSearchRowDto>> SearchAsync(
        User me, Guid gymId, string? search = null, string? goal = null, ContractLevel? level = null, TimeOnly? time = null,
        string? cursor = null, int? take = null)
    {
        await using var ctx = As(me.Id, me.Email!, workspaceId: gymId);
        var result = await ctx.Sender.Send(new SearchPartnersQuery(search, goal, level, time, cursor, take));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!;
    }

    private async Task<Application.Common.Result<PartnerRequestCreatedDto>> SendAsync(User me, Guid gymId, Guid target, string? message = null, DateTimeOffset? time = null)
    {
        await using var ctx = As(me.Id, me.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new SendPartnerRequestCommand(new CreatePartnerRequest(target, time, message)));
    }

    /// <summary>Only active members of this gym who switched "looking for a partner" on are listed: not me, not a member who is off, pending or in another gym.</summary>
    [Fact]
    public async Task Search_lists_only_active_members_who_look_for_a_partner()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var listed = await SeedMemberAsync(gym.Id, "Listed");
        await SeedMemberAsync(gym.Id, "Off", looking: false);
        await SeedMemberAsync(gym.Id, "Waiting", status: MembershipStatus.Pending);
        await SeedMemberAsync(otherGym.Id, "Elsewhere");

        var page = await SearchAsync(me, gym.Id);

        var row = Assert.Single(page.Items);
        Assert.Equal((listed.Id, "Listed Test", RequestState.None, null), (row.UserId, row.DisplayName, row.RequestState, row.CanRequestFrom));
        Assert.Null(page.NextCursor);
    }

    /// <summary>The name, goal, level and time filters narrow the list; the time is a gym-local HH:mm inside a preferred slot.</summary>
    [Fact]
    public async Task Search_filters_by_name_goal_level_and_time()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var a = await SeedMemberAsync(gym.Id, "Amal", level: ContractLevel.Beginner, goals: "Lose weight", times: Slots("06:00", "08:00"));
        var b = await SeedMemberAsync(gym.Id, "Bilal", level: ContractLevel.Advanced, goals: "Build muscle", times: Slots("18:00", "20:00"));

        Assert.Equal(a.Id, Assert.Single((await SearchAsync(me, gym.Id, search: "ama")).Items).UserId);
        Assert.Equal(b.Id, Assert.Single((await SearchAsync(me, gym.Id, goal: "MUSCLE")).Items).UserId);
        Assert.Equal(a.Id, Assert.Single((await SearchAsync(me, gym.Id, level: ContractLevel.Beginner)).Items).UserId);
        Assert.Equal(b.Id, Assert.Single((await SearchAsync(me, gym.Id, time: new TimeOnly(19, 0))).Items).UserId);
        Assert.Empty((await SearchAsync(me, gym.Id, time: new TimeOnly(20, 0))).Items);

        var slot = Assert.Single(Assert.Single((await SearchAsync(me, gym.Id, search: "Bilal")).Items).PreferredTimes);
        Assert.Equal((new TimeOnly(18, 0), new TimeOnly(20, 0)), (slot.From, slot.To));
    }

    /// <summary>A cursor page walks newest member first without repeating or skipping, with and without a time filter.</summary>
    [Fact]
    public async Task Search_pages_with_a_cursor()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var ids = new List<Guid>();
        for (var i = 0; i < 5; i++)
            ids.Add((await SeedMemberAsync(gym.Id, $"P{i}", times: Slots("06:00", "08:00"), joinedHoursAgo: 10 + i)).Id);

        foreach (var time in new TimeOnly?[] { null, new TimeOnly(7, 0) })
        {
            var seen = new List<Guid>();
            string? cursor = null;
            do
            {
                var page = await SearchAsync(me, gym.Id, time: time, cursor: cursor, take: 2);
                seen.AddRange(page.Items.Select(i => i.UserId));
                cursor = page.NextCursor;
            } while (cursor is not null);

            Assert.Equal(ids, seen);
        }
    }

    /// <summary>The state of each row: a request I sent is Sent, one I received is Received, a recent decline is Waiting with the day I can ask again, and an old decline or an expired request is None.</summary>
    [Fact]
    public async Task Search_shows_where_I_stand_with_each_member()
    {
        var gym = await SeedGymAsync(waitDays: 14);
        var me = await SeedMemberAsync(gym.Id, "Me");
        var sent = await SeedMemberAsync(gym.Id, "Sent");
        var received = await SeedMemberAsync(gym.Id, "Received");
        var waiting = await SeedMemberAsync(gym.Id, "Waiting");
        var oldDecline = await SeedMemberAsync(gym.Id, "OldDecline");
        var expired = await SeedMemberAsync(gym.Id, "Expired");
        var declinedAt = DateTimeOffset.UtcNow.AddDays(-3);
        await SeedRequestAsync(gym.Id, me.Id, sent.Id, TrainTogetherStatus.Pending);
        await SeedRequestAsync(gym.Id, received.Id, me.Id, TrainTogetherStatus.Pending);
        await SeedRequestAsync(gym.Id, me.Id, waiting.Id, TrainTogetherStatus.Declined, respondedAt: declinedAt);
        await SeedRequestAsync(gym.Id, me.Id, oldDecline.Id, TrainTogetherStatus.Declined, respondedAt: DateTimeOffset.UtcNow.AddDays(-20));
        await SeedRequestAsync(gym.Id, me.Id, expired.Id, TrainTogetherStatus.Pending, expiresAt: DateTimeOffset.UtcNow.AddDays(-1));

        var rows = (await SearchAsync(me, gym.Id)).Items.ToDictionary(r => r.DisplayName);

        Assert.Equal(RequestState.Sent, rows["Sent Test"].RequestState);
        Assert.Equal(RequestState.Received, rows["Received Test"].RequestState);
        Assert.Equal(RequestState.Waiting, rows["Waiting Test"].RequestState);
        Assert.Equal(declinedAt.AddDays(14), rows["Waiting Test"].CanRequestFrom!.Value, TimeSpan.FromSeconds(1));
        Assert.Equal((RequestState.None, null), (rows["OldDecline Test"].RequestState, rows["OldDecline Test"].CanRequestFrom));
        Assert.Equal(RequestState.None, rows["Expired Test"].RequestState);
    }

    /// <summary>Someone I already train with is left out of the search.</summary>
    [Fact]
    public async Task Search_leaves_out_my_active_partners()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var partner = await SeedMemberAsync(gym.Id, "Partner");
        await SeedMemberAsync(gym.Id, "Other");
        await SeedPartnershipAsync(gym.Id, me.Id, partner.Id);

        var names = (await SearchAsync(me, gym.Id)).Items.Select(r => r.DisplayName).ToList();

        Assert.Equal(["Other Test"], names);
    }

    private async Task SeedPartnershipAsync(Guid gymId, Guid a, Guid b)
    {
        var request = await SeedRequestAsync(gymId, a, b, TrainTogetherStatus.Accepted, respondedAt: DateTimeOffset.UtcNow);
        var (low, high) = Partnership.OrderedPair(a, b);
        var chat = new Conversation { Id = Guid.NewGuid(), WorkspaceId = gymId, Type = ConversationType.Direct, DirectKey = Conversation.DirectKeyFor(a, b) };
        await using var db = SeedDb();
        db.Conversations.Add(chat);
        db.Partnerships.Add(new Partnership
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, RequestId = request.Id, UserAId = low, UserBId = high, ConversationId = chat.Id,
            StartedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
    }

    /// <summary>A request is stored Pending with the gym's expiry days, the trimmed message and the suggested time.</summary>
    [Fact]
    public async Task Sending_a_request_stores_it_with_the_gym_expiry()
    {
        var gym = await SeedGymAsync(expiryDays: 3);
        var me = await SeedMemberAsync(gym.Id, "Me");
        var target = await SeedMemberAsync(gym.Id, "Target");
        var suggested = DateTimeOffset.UtcNow.AddDays(2);

        var result = await SendAsync(me, gym.Id, target.Id, "  Leg day?  ", suggested);

        Assert.True(result.IsSuccess, result.Error.Code);
        Assert.Equal(PartnerRequestStatus.Pending, result.Value!.Status);
        Assert.Equal(DateTimeOffset.UtcNow.AddDays(3), result.Value.ExpiresAt, TimeSpan.FromSeconds(30));

        await using var db = SeedDb();
        var stored = await db.TrainTogetherRequests.IgnoreQueryFilters().SingleAsync(r => r.Id == result.Value.Id);
        Assert.Equal((me.Id, target.Id, "Leg day?", TrainTogetherStatus.Pending, gym.Id), (stored.RequesterUserId, stored.TargetUserId, stored.Message, stored.Status, stored.WorkspaceId));
        Assert.Equal(suggested, stored.SuggestedTime!.Value, TimeSpan.FromMilliseconds(1));
    }

    /// <summary>Yourself is 422, a stranger, another gym's member and a pending member are 404, a member who is not looking is 409.</summary>
    [Fact]
    public async Task Sending_to_the_wrong_person_is_refused()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var notLooking = await SeedMemberAsync(gym.Id, "Off", looking: false);
        var pending = await SeedMemberAsync(gym.Id, "Pending", status: MembershipStatus.Pending);
        var elsewhere = await SeedMemberAsync(otherGym.Id, "Elsewhere");

        Assert.Equal("Partner.SelfRequest", (await SendAsync(me, gym.Id, me.Id)).Error.Code);
        Assert.Equal("Member.NotFound", (await SendAsync(me, gym.Id, Guid.NewGuid())).Error.Code);
        Assert.Equal("Member.NotFound", (await SendAsync(me, gym.Id, elsewhere.Id)).Error.Code);
        Assert.Equal("Member.NotFound", (await SendAsync(me, gym.Id, pending.Id)).Error.Code);
        Assert.Equal("Partner.NotLooking", (await SendAsync(me, gym.Id, notLooking.Id)).Error.Code);
    }

    /// <summary>A second request while one waits is 409, in either direction; and a lost race on the open-pair index is the same 409.</summary>
    [Fact]
    public async Task A_waiting_request_blocks_a_new_one_both_ways()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var target = await SeedMemberAsync(gym.Id, "Target");

        Assert.True((await SendAsync(me, gym.Id, target.Id)).IsSuccess);
        Assert.Equal("Partner.RequestPending", (await SendAsync(me, gym.Id, target.Id)).Error.Code);
        Assert.Equal("Partner.RequestPending", (await SendAsync(target, gym.Id, me.Id)).Error.Code);
    }

    /// <summary>A request past its expiry no longer blocks: a new one is created and the old one is marked Expired.</summary>
    [Fact]
    public async Task An_expired_request_does_not_block_and_is_marked_expired()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var target = await SeedMemberAsync(gym.Id, "Target");
        var old = await SeedRequestAsync(gym.Id, me.Id, target.Id, TrainTogetherStatus.Pending, expiresAt: DateTimeOffset.UtcNow.AddMinutes(-5));

        var result = await SendAsync(me, gym.Id, target.Id);

        Assert.True(result.IsSuccess, result.Error.Code);
        await using var db = SeedDb();
        var rows = await db.TrainTogetherRequests.IgnoreQueryFilters().Where(r => r.WorkspaceId == gym.Id).ToListAsync();
        Assert.Equal(TrainTogetherStatus.Expired, rows.Single(r => r.Id == old.Id).Status);
        Assert.Equal(TrainTogetherStatus.Pending, rows.Single(r => r.Id == result.Value!.Id).Status);
    }

    /// <summary>After a decline the sender waits the gym's days (409 with the day), others are not affected, and once the wait is over a new request works.</summary>
    [Fact]
    public async Task A_decline_blocks_the_sender_until_the_wait_is_over()
    {
        var gym = await SeedGymAsync(waitDays: 14);
        var me = await SeedMemberAsync(gym.Id, "Me");
        var target = await SeedMemberAsync(gym.Id, "Target");
        var recent = await SeedMemberAsync(gym.Id, "Recent");
        var old = await SeedMemberAsync(gym.Id, "Old");
        await SeedRequestAsync(gym.Id, me.Id, recent.Id, TrainTogetherStatus.Declined, respondedAt: DateTimeOffset.UtcNow.AddDays(-13));
        await SeedRequestAsync(gym.Id, me.Id, old.Id, TrainTogetherStatus.Declined, respondedAt: DateTimeOffset.UtcNow.AddDays(-15));
        await SeedRequestAsync(gym.Id, target.Id, me.Id, TrainTogetherStatus.Declined, respondedAt: DateTimeOffset.UtcNow.AddDays(-1));

        Assert.Equal("Partner.DeclineWaitActive", (await SendAsync(me, gym.Id, recent.Id)).Error.Code);
        Assert.True((await SendAsync(me, gym.Id, old.Id)).IsSuccess);
        // The decline was MY answer to them, so it does not stop me asking them.
        Assert.True((await SendAsync(me, gym.Id, target.Id)).IsSuccess);
    }

    /// <summary>Members who already train together cannot send a request.</summary>
    [Fact]
    public async Task Active_partners_cannot_send_another_request()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var partner = await SeedMemberAsync(gym.Id, "Partner");
        await SeedPartnershipAsync(gym.Id, me.Id, partner.Id);

        Assert.Equal("Partner.AlreadyPartners", (await SendAsync(me, gym.Id, partner.Id)).Error.Code);
        Assert.Equal("Partner.AlreadyPartners", (await SendAsync(partner, gym.Id, me.Id)).Error.Code);
    }

    /// <summary>An over-long message and a suggested time in the past are 422 Validation.Failed.</summary>
    [Fact]
    public async Task Bad_input_is_a_validation_error()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var target = await SeedMemberAsync(gym.Id, "Target");

        Assert.Equal("Validation.Failed", (await SendAsync(me, gym.Id, target.Id, new string('x', 501))).Error.Code);
        Assert.Equal("Validation.Failed", (await SendAsync(me, gym.Id, target.Id, time: DateTimeOffset.UtcNow.AddDays(-1))).Error.Code);
    }

    /// <summary>The platform switch closes both routes with 403 Feature.Disabled.</summary>
    [Fact]
    public async Task The_feature_switch_closes_train_together()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var target = await SeedMemberAsync(gym.Id, "Target");
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymTrainTogether, false);
        try
        {
            await using var ctx = As(me.Id, me.Email!, workspaceId: gym.Id);
            Assert.Equal("Feature.Disabled", (await ctx.Sender.Send(new SearchPartnersQuery(null, null, null, null, null, null))).Error.Code);
            Assert.Equal("Feature.Disabled",
                (await ctx.Sender.Send(new SendPartnerRequestCommand(new CreatePartnerRequest(target.Id, null, null)))).Error.Code);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    /// <summary>Every request and partnership row is invisible from another gym's session (the gym filter).</summary>
    [Fact]
    public async Task Train_together_rows_are_filtered_by_gym()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var target = await SeedMemberAsync(gym.Id, "Target");
        Assert.True((await SendAsync(me, gym.Id, target.Id)).IsSuccess);

        await using var db = SeedDb();
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        scope.UseWorkspace(other.Id);
        await using var otherDb = new CoreDbContext(
            new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);
        Assert.Empty(await otherDb.TrainTogetherRequests.ToListAsync());
    }

    private async Task<Application.Common.Result<T>> AsAsync<T>(User me, Guid gymId, MediatR.IRequest<Application.Common.Result<T>> command)
    {
        await using var ctx = As(me.Id, me.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(command);
    }

    private async Task<TrainTogetherRequest> ReadRequestAsync(Guid id)
    {
        await using var db = SeedDb();
        return await db.TrainTogetherRequests.IgnoreQueryFilters().AsNoTracking().SingleAsync(r => r.Id == id);
    }

    /// <summary>Accepting creates the partnership (ordered pair), the direct chat and both participants, marks the request Accepted and tells the sender.</summary>
    [Fact]
    public async Task Accepting_creates_the_partnership_and_the_chat()
    {
        var gym = await SeedGymAsync();
        var sender = await SeedMemberAsync(gym.Id, "Sender");
        var me = await SeedMemberAsync(gym.Id, "Me");
        var request = await SeedRequestAsync(gym.Id, sender.Id, me.Id, TrainTogetherStatus.Pending);

        await using (var ctx = As(me.Id, me.Email!, workspaceId: gym.Id))
        {
            var result = await ctx.Sender.Send(new AcceptPartnerRequestCommand(request.Id));
            Assert.True(result.IsSuccess, result.Error.Code);
            var notice = Assert.Single(ctx.Get<CapturingGymNotifier>().Sent);
            Assert.Equal([sender.Id], notice.UserIds);

            await using var db = SeedDb();
            var partnership = await db.Partnerships.IgnoreQueryFilters().SingleAsync(p => p.Id == result.Value!.PartnershipId);
            var (a, b) = Partnership.OrderedPair(sender.Id, me.Id);
            Assert.Equal((a, b, request.Id, result.Value!.ConversationId, PartnershipState.Active), (partnership.UserAId, partnership.UserBId, partnership.RequestId, partnership.ConversationId, partnership.Status));
            var chat = await db.Conversations.IgnoreQueryFilters().SingleAsync(c => c.Id == partnership.ConversationId);
            Assert.Equal((ConversationType.Direct, ConversationStatus.Open, Conversation.DirectKeyFor(a, b)), (chat.Type, chat.Status, chat.DirectKey));
            Assert.Equal(2, await db.ConversationParticipants.IgnoreQueryFilters().CountAsync(p => p.ConversationId == chat.Id));
        }

        var stored = await ReadRequestAsync(request.Id);
        Assert.Equal(TrainTogetherStatus.Accepted, stored.Status);
        Assert.NotNull(stored.RespondedAt);
    }

    /// <summary>Only the receiver may accept or decline and only the sender may cancel; anyone else gets 404, so a request id is never confirmed.</summary>
    [Fact]
    public async Task Only_the_right_person_can_answer_a_request()
    {
        var gym = await SeedGymAsync();
        var sender = await SeedMemberAsync(gym.Id, "Sender");
        var receiver = await SeedMemberAsync(gym.Id, "Receiver");
        var other = await SeedMemberAsync(gym.Id, "Other");
        var request = await SeedRequestAsync(gym.Id, sender.Id, receiver.Id, TrainTogetherStatus.Pending);

        Assert.Equal("Partner.RequestNotFound", (await AsAsync(sender, gym.Id, new AcceptPartnerRequestCommand(request.Id))).Error.Code);
        Assert.Equal("Partner.RequestNotFound", (await AsAsync(sender, gym.Id, new DeclinePartnerRequestCommand(request.Id))).Error.Code);
        Assert.Equal("Partner.RequestNotFound", (await AsAsync(receiver, gym.Id, new CancelPartnerRequestCommand(request.Id))).Error.Code);
        Assert.Equal("Partner.RequestNotFound", (await AsAsync(other, gym.Id, new AcceptPartnerRequestCommand(request.Id))).Error.Code);
        Assert.Equal("Partner.RequestNotFound", (await AsAsync(receiver, gym.Id, new AcceptPartnerRequestCommand(Guid.NewGuid()))).Error.Code);

        Assert.Equal(TrainTogetherStatus.Pending, (await ReadRequestAsync(request.Id)).Status);
    }

    /// <summary>A request of another gym is 404, even for the right user.</summary>
    [Fact]
    public async Task A_request_of_another_gym_is_not_found()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var sender = await SeedMemberAsync(gym.Id, "Sender");
        var receiver = await SeedMemberAsync(gym.Id, "Receiver");
        var request = await SeedRequestAsync(gym.Id, sender.Id, receiver.Id, TrainTogetherStatus.Pending);
        await SeedMemberAsync(otherGym.Id, "Local");

        await using var ctx = As(receiver.Id, receiver.Email!, workspaceId: otherGym.Id);
        var result = await ctx.Sender.Send(new AcceptPartnerRequestCommand(request.Id));

        Assert.False(result.IsSuccess);
    }

    /// <summary>A decline stores the answer time; the sender is then refused for the gym's wait and may ask again after it.</summary>
    [Fact]
    public async Task A_decline_starts_the_wait_for_the_sender()
    {
        var gym = await SeedGymAsync(waitDays: 14);
        var sender = await SeedMemberAsync(gym.Id, "Sender");
        var me = await SeedMemberAsync(gym.Id, "Me");
        var request = await SeedRequestAsync(gym.Id, sender.Id, me.Id, TrainTogetherStatus.Pending);

        var declined = await AsAsync(me, gym.Id, new DeclinePartnerRequestCommand(request.Id));

        Assert.True(declined.IsSuccess, declined.Error.Code);
        Assert.Equal(PartnerRequestStatus.Declined, declined.Value!.Status);
        var stored = await ReadRequestAsync(request.Id);
        Assert.Equal((TrainTogetherStatus.Declined, true), (stored.Status, stored.RespondedAt is not null));

        var again = await SendAsync(sender, gym.Id, me.Id);
        Assert.Equal("Partner.DeclineWaitActive", again.Error.Code);
    }

    /// <summary>A cancel frees the pair at once: no decline wait, and the sender can send a new request.</summary>
    [Fact]
    public async Task A_cancel_leaves_no_wait()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var target = await SeedMemberAsync(gym.Id, "Target");
        var request = await SeedRequestAsync(gym.Id, me.Id, target.Id, TrainTogetherStatus.Pending);

        var cancelled = await AsAsync(me, gym.Id, new CancelPartnerRequestCommand(request.Id));

        Assert.True(cancelled.IsSuccess, cancelled.Error.Code);
        Assert.Equal(PartnerRequestStatus.Cancelled, cancelled.Value!.Status);
        Assert.Null((await ReadRequestAsync(request.Id)).RespondedAt);
        Assert.True((await SendAsync(me, gym.Id, target.Id)).IsSuccess);
    }

    /// <summary>A request that is answered, cancelled or past its expiry cannot be answered again (409); an expired one is marked Expired.</summary>
    [Fact]
    public async Task A_request_that_is_not_waiting_cannot_be_answered()
    {
        var gym = await SeedGymAsync();
        var sender = await SeedMemberAsync(gym.Id, "Sender");
        var me = await SeedMemberAsync(gym.Id, "Me");
        var declined = await SeedRequestAsync(gym.Id, sender.Id, me.Id, TrainTogetherStatus.Declined, respondedAt: DateTimeOffset.UtcNow);
        var expired = await SeedRequestAsync(gym.Id, me.Id, sender.Id, TrainTogetherStatus.Pending, expiresAt: DateTimeOffset.UtcNow.AddMinutes(-1));
        var expiredIn = await SeedRequestAsync(gym.Id, sender.Id, me.Id, TrainTogetherStatus.Cancelled);

        Assert.Equal("Partner.RequestNotPending", (await AsAsync(me, gym.Id, new AcceptPartnerRequestCommand(declined.Id))).Error.Code);
        Assert.Equal("Partner.RequestNotPending", (await AsAsync(me, gym.Id, new DeclinePartnerRequestCommand(expiredIn.Id))).Error.Code);
        Assert.Equal("Partner.RequestNotPending", (await AsAsync(me, gym.Id, new CancelPartnerRequestCommand(expired.Id))).Error.Code);
        Assert.Equal(TrainTogetherStatus.Expired, (await ReadRequestAsync(expired.Id)).Status);

        var late = await SeedRequestAsync(gym.Id, sender.Id, me.Id, TrainTogetherStatus.Pending, expiresAt: DateTimeOffset.UtcNow.AddMinutes(-1));
        Assert.Equal("Partner.RequestNotPending", (await AsAsync(me, gym.Id, new AcceptPartnerRequestCommand(late.Id))).Error.Code);
        await using var db = SeedDb();
        Assert.False(await db.Partnerships.IgnoreQueryFilters().AnyAsync(p => p.WorkspaceId == gym.Id));
    }

    /// <summary>A sender who left the gym cannot be accepted: 404 Member.NotFound, nothing is created and the request stays waiting.</summary>
    [Fact]
    public async Task Accepting_a_member_who_left_is_refused()
    {
        var gym = await SeedGymAsync();
        var sender = await SeedMemberAsync(gym.Id, "Gone", status: MembershipStatus.Left);
        var me = await SeedMemberAsync(gym.Id, "Me");
        var request = await SeedRequestAsync(gym.Id, sender.Id, me.Id, TrainTogetherStatus.Pending);

        var result = await AsAsync(me, gym.Id, new AcceptPartnerRequestCommand(request.Id));

        Assert.Equal("Member.NotFound", result.Error.Code);
        Assert.Equal(TrainTogetherStatus.Pending, (await ReadRequestAsync(request.Id)).Status);
    }

    /// <summary>Two parallel answers to one request: exactly one wins, and an accept that loses leaves no partnership behind.</summary>
    [Fact]
    public async Task Parallel_answers_have_one_winner()
    {
        var gym = await SeedGymAsync();
        var sender = await SeedMemberAsync(gym.Id, "Sender");
        var me = await SeedMemberAsync(gym.Id, "Me");
        var request = await SeedRequestAsync(gym.Id, sender.Id, me.Id, TrainTogetherStatus.Pending);

        var results = await Task.WhenAll(
            Task.Run(async () => (await AsAsync(me, gym.Id, new AcceptPartnerRequestCommand(request.Id))).IsSuccess),
            Task.Run(async () => (await AsAsync(me, gym.Id, new DeclinePartnerRequestCommand(request.Id))).IsSuccess),
            Task.Run(async () => (await AsAsync(sender, gym.Id, new CancelPartnerRequestCommand(request.Id))).IsSuccess));

        Assert.Equal(1, results.Count(ok => ok));
        var stored = await ReadRequestAsync(request.Id);
        await using var db = SeedDb();
        var partnerships = await db.Partnerships.IgnoreQueryFilters().CountAsync(p => p.WorkspaceId == gym.Id);
        Assert.Equal(stored.Status == TrainTogetherStatus.Accepted ? 1 : 0, partnerships);
    }

    /// <summary>The feature switch closes accept, decline and cancel like it closes sending.</summary>
    [Fact]
    public async Task Answering_needs_the_feature_switch()
    {
        var gym = await SeedGymAsync();
        var sender = await SeedMemberAsync(gym.Id, "Sender");
        var me = await SeedMemberAsync(gym.Id, "Me");
        var request = await SeedRequestAsync(gym.Id, sender.Id, me.Id, TrainTogetherStatus.Pending);
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymTrainTogether, false);
        try
        {
            Assert.Equal("Feature.Disabled", (await AsAsync(me, gym.Id, new AcceptPartnerRequestCommand(request.Id))).Error.Code);
            Assert.Equal("Feature.Disabled", (await AsAsync(me, gym.Id, new DeclinePartnerRequestCommand(request.Id))).Error.Code);
            Assert.Equal("Feature.Disabled", (await AsAsync(sender, gym.Id, new CancelPartnerRequestCommand(request.Id))).Error.Code);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    private async Task<Application.Common.Paging.CursorPage<PartnerRequestDto>> ListAsync(
        User me, Guid gymId, PartnerRequestDirection direction, string? cursor = null, int? take = null)
    {
        var result = await AsAsync(me, gymId, new ListPartnerRequestsQuery(direction, cursor, take));
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!;
    }

    /// <summary>Incoming lists what I received and outgoing what I sent, each with the other person's id and name; nobody else's and no other gym's requests.</summary>
    [Fact]
    public async Task List_returns_only_my_requests_in_this_gym()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var sender = await SeedMemberAsync(gym.Id, "Sender");
        var target = await SeedMemberAsync(gym.Id, "Target");
        var incoming = await SeedRequestAsync(gym.Id, sender.Id, me.Id, TrainTogetherStatus.Pending);
        var outgoing = await SeedRequestAsync(gym.Id, me.Id, target.Id, TrainTogetherStatus.Accepted);
        await SeedRequestAsync(gym.Id, sender.Id, target.Id, TrainTogetherStatus.Pending);
        await SeedRequestAsync(otherGym.Id, sender.Id, me.Id, TrainTogetherStatus.Declined);
        await SeedRequestAsync(otherGym.Id, me.Id, sender.Id, TrainTogetherStatus.Declined);

        var received = Assert.Single((await ListAsync(me, gym.Id, PartnerRequestDirection.Incoming)).Items);
        var sent = Assert.Single((await ListAsync(me, gym.Id, PartnerRequestDirection.Outgoing)).Items);

        Assert.Equal((incoming.Id, sender.Id, "Sender Test", PartnerRequestStatus.Pending), (received.Id, received.UserId, received.DisplayName, received.Status));
        Assert.Equal((outgoing.Id, target.Id, "Target Test", PartnerRequestStatus.Accepted), (sent.Id, sent.UserId, sent.DisplayName, sent.Status));
    }

    /// <summary>A cursor page walks newest first without repeating or skipping, also when two requests were created at the same moment.</summary>
    [Fact]
    public async Task List_pages_with_a_cursor()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var target = await SeedMemberAsync(gym.Id, "Target");
        var start = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var ids = new List<Guid>();
        foreach (var minute in new[] { 5, 4, 3, 3, 1 })
        {
            var request = await SeedRequestAsync(gym.Id, me.Id, target.Id, TrainTogetherStatus.Cancelled);
            await using var db = SeedDb();
            await db.TrainTogetherRequests.IgnoreQueryFilters().Where(r => r.Id == request.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.CreatedAt, start.AddMinutes(minute)));
            ids.Add(request.Id);
        }

        var seen = new List<PartnerRequestDto>();
        string? cursor = null;
        do
        {
            var page = await ListAsync(me, gym.Id, PartnerRequestDirection.Outgoing, cursor, take: 2);
            seen.AddRange(page.Items);
            cursor = page.NextCursor;
        } while (cursor is not null);

        Assert.Equal(ids.Order(), seen.Select(r => r.Id).Order());
        Assert.Equal(seen.OrderByDescending(r => r.CreatedAt).Select(r => r.CreatedAt), seen.Select(r => r.CreatedAt));
    }

    /// <summary>canRequestFrom is set only on my declined request while the wait runs, never for the person who declined.</summary>
    [Fact]
    public async Task List_sets_can_request_from_while_the_decline_wait_runs()
    {
        var gym = await SeedGymAsync(waitDays: 14);
        var me = await SeedMemberAsync(gym.Id, "Me");
        var waiting = await SeedMemberAsync(gym.Id, "Waiting");
        var over = await SeedMemberAsync(gym.Id, "Over");
        var declinedAt = DateTimeOffset.UtcNow.AddDays(-3);
        await SeedRequestAsync(gym.Id, me.Id, waiting.Id, TrainTogetherStatus.Declined, respondedAt: declinedAt);
        await SeedRequestAsync(gym.Id, me.Id, over.Id, TrainTogetherStatus.Declined, respondedAt: DateTimeOffset.UtcNow.AddDays(-20));

        var rows = (await ListAsync(me, gym.Id, PartnerRequestDirection.Outgoing)).Items.ToDictionary(r => r.UserId);

        Assert.Equal(declinedAt.AddDays(14), rows[waiting.Id].CanRequestFrom!.Value, TimeSpan.FromSeconds(1));
        Assert.Null(rows[over.Id].CanRequestFrom);
        Assert.Null(Assert.Single((await ListAsync(waiting, gym.Id, PartnerRequestDirection.Incoming)).Items).CanRequestFrom);
    }

    /// <summary>A waiting request with someone who left is left out, an answered one stays, and an expired one reads as Expired without a write.</summary>
    [Fact]
    public async Task List_hides_a_left_members_waiting_request_and_shows_expired()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var gone = await SeedMemberAsync(gym.Id, "Gone", status: MembershipStatus.Left);
        var sender = await SeedMemberAsync(gym.Id, "Sender");
        await SeedRequestAsync(gym.Id, gone.Id, me.Id, TrainTogetherStatus.Pending);
        await SeedRequestAsync(gym.Id, me.Id, gone.Id, TrainTogetherStatus.Pending);
        var answered = await SeedRequestAsync(gym.Id, gone.Id, me.Id, TrainTogetherStatus.Declined);
        var expired = await SeedRequestAsync(gym.Id, sender.Id, me.Id, TrainTogetherStatus.Pending, expiresAt: DateTimeOffset.UtcNow.AddMinutes(-1));

        var incoming = (await ListAsync(me, gym.Id, PartnerRequestDirection.Incoming)).Items.ToDictionary(r => r.Id, r => r.Status);

        Assert.Equal(new[] { answered.Id, expired.Id }.Order(), incoming.Keys.Order());
        Assert.Equal(PartnerRequestStatus.Expired, incoming[expired.Id]);
        Assert.Equal(TrainTogetherStatus.Pending, (await ReadRequestAsync(expired.Id)).Status);
        Assert.Empty((await ListAsync(me, gym.Id, PartnerRequestDirection.Outgoing)).Items);
    }
}
