using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Common.Features;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Chat.Queries.SearchPartners;
using Core.Domain.Chat;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;
using ContractLevel = Core.Application.Features.Gyms.Contracts.ExperienceLevel;

namespace Core.Test;

/// <summary>M8.3-B train together on the real database: partner search (who is listed, filters, paging, request state) and the gym filter on the new tables.</summary>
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

    /// <summary>The platform switch closes the search with 403 Feature.Disabled.</summary>
    [Fact]
    public async Task The_feature_switch_closes_train_together()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymTrainTogether, false);
        try
        {
            await using var ctx = As(me.Id, me.Email!, workspaceId: gym.Id);
            Assert.Equal("Feature.Disabled", (await ctx.Sender.Send(new SearchPartnersQuery(null, null, null, null, null, null))).Error.Code);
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
        await SeedRequestAsync(gym.Id, me.Id, target.Id, TrainTogetherStatus.Pending);

        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        scope.UseWorkspace(other.Id);
        await using var otherDb = new CoreDbContext(
            new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);
        Assert.Empty(await otherDb.TrainTogetherRequests.ToListAsync());
    }
}
