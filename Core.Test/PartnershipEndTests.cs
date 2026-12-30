using Microsoft.EntityFrameworkCore;
using Core.Application.Features.Chat.Commands.EndPartnership;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Chat.Queries.GetMyPartnerships;
using Core.Domain.Chat;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>M8.5-B ending a partnership on the real database: who may end it, the read-only chat that keeps its history, and the list of my partnerships.</summary>
[Collection("Integration")]
public sealed class PartnershipEndTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"pe-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<User> SeedMemberAsync(Guid gymId, string first)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"pe-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = first, LastName = "Test", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = GymRoles.MemberId, Status = MembershipStatus.Active,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow.AddHours(-1),
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Partnership> SeedPartnershipAsync(Guid gymId, Guid a, Guid b)
    {
        var request = new TrainTogetherRequest
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, RequesterUserId = a, TargetUserId = b, Status = TrainTogetherStatus.Accepted,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(3), RespondedAt = DateTimeOffset.UtcNow,
        };
        var (low, high) = Partnership.OrderedPair(a, b);
        var chat = new Conversation { Id = Guid.NewGuid(), WorkspaceId = gymId, Type = ConversationType.Direct, DirectKey = Conversation.DirectKeyFor(a, b) };
        var partnership = new Partnership
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, RequestId = request.Id, UserAId = low, UserBId = high, ConversationId = chat.Id,
            StartedAt = DateTimeOffset.UtcNow.AddDays(-1),
        };
        await using var db = SeedDb();
        db.TrainTogetherRequests.Add(request);
        db.Conversations.Add(chat);
        db.Partnerships.Add(partnership);
        db.Messages.Add(new Message
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, ConversationId = chat.Id, SenderUserId = a, Body = "see you at 6",
            Status = MessageStatus.Sent, SentAt = DateTimeOffset.UtcNow.AddHours(-2),
        });
        await db.SaveChangesAsync();
        return partnership;
    }

    /// <summary>Either partner can end it: the partnership is Ended with who and when, and the chat is read-only with its message kept.</summary>
    [Fact]
    public async Task Ending_makes_the_chat_read_only_and_keeps_the_history()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var partner = await SeedMemberAsync(gym.Id, "Partner");
        var partnership = await SeedPartnershipAsync(gym.Id, me.Id, partner.Id);

        await using (var ctx = As(partner.Id, partner.Email!, workspaceId: gym.Id))
        {
            var result = await ctx.Sender.Send(new EndPartnershipCommand(partnership.Id));
            Assert.True(result.IsSuccess, result.Error.Code);
            Assert.Equal(PartnershipStatus.Ended, result.Value!.Status);
        }

        await using var db = SeedDb();
        var stored = await db.Partnerships.IgnoreQueryFilters().SingleAsync(p => p.Id == partnership.Id);
        Assert.Equal((PartnershipState.Ended, partner.Id), (stored.Status, stored.EndedByUserId));
        Assert.NotNull(stored.EndedAt);
        var chat = await db.Conversations.IgnoreQueryFilters().SingleAsync(c => c.Id == partnership.ConversationId);
        Assert.Equal(ConversationStatus.ReadOnly, chat.Status);
        Assert.NotNull(chat.ClosedAt);
        Assert.Equal(1, await db.Messages.IgnoreQueryFilters().CountAsync(m => m.ConversationId == chat.Id && m.Status == MessageStatus.Sent));
    }

    /// <summary>A second end is 409, and it does not change who ended it or when.</summary>
    [Fact]
    public async Task Ending_twice_is_a_conflict()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var partner = await SeedMemberAsync(gym.Id, "Partner");
        var partnership = await SeedPartnershipAsync(gym.Id, me.Id, partner.Id);

        await using (var ctx = As(me.Id, me.Email!, workspaceId: gym.Id))
            Assert.True((await ctx.Sender.Send(new EndPartnershipCommand(partnership.Id))).IsSuccess);
        await using (var ctx = As(partner.Id, partner.Email!, workspaceId: gym.Id))
        {
            var result = await ctx.Sender.Send(new EndPartnershipCommand(partnership.Id));
            Assert.Equal("Partner.AlreadyEnded", result.Error.Code);
        }

        await using var db = SeedDb();
        Assert.Equal(me.Id, (await db.Partnerships.IgnoreQueryFilters().SingleAsync(p => p.Id == partnership.Id)).EndedByUserId);
    }

    /// <summary>A person outside the pair and an unknown id both get 404, and nothing changes.</summary>
    [Fact]
    public async Task Someone_else_cannot_end_it()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var partner = await SeedMemberAsync(gym.Id, "Partner");
        var stranger = await SeedMemberAsync(gym.Id, "Stranger");
        var partnership = await SeedPartnershipAsync(gym.Id, me.Id, partner.Id);

        await using (var ctx = As(stranger.Id, stranger.Email!, workspaceId: gym.Id))
        {
            Assert.Equal("Partner.PartnershipNotFound", (await ctx.Sender.Send(new EndPartnershipCommand(partnership.Id))).Error.Code);
            Assert.Equal("Partner.PartnershipNotFound", (await ctx.Sender.Send(new EndPartnershipCommand(Guid.NewGuid()))).Error.Code);
        }

        await using var db = SeedDb();
        Assert.Equal(PartnershipState.Active, (await db.Partnerships.IgnoreQueryFilters().SingleAsync(p => p.Id == partnership.Id)).Status);
    }

    /// <summary>The list holds my partnerships only, active before ended, each with the other person and the chat.</summary>
    [Fact]
    public async Task My_partnerships_lists_active_then_ended()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me");
        var first = await SeedMemberAsync(gym.Id, "First");
        var second = await SeedMemberAsync(gym.Id, "Second");
        var other = await SeedMemberAsync(gym.Id, "Other");
        var ended = await SeedPartnershipAsync(gym.Id, me.Id, first.Id);
        var active = await SeedPartnershipAsync(gym.Id, me.Id, second.Id);
        await SeedPartnershipAsync(gym.Id, first.Id, other.Id);

        await using var ctx = As(me.Id, me.Email!, workspaceId: gym.Id);
        Assert.True((await ctx.Sender.Send(new EndPartnershipCommand(ended.Id))).IsSuccess);
        var result = await ctx.Sender.Send(new GetMyPartnershipsQuery());

        Assert.True(result.IsSuccess, result.Error.Code);
        var items = result.Value!.Items;
        Assert.Equal([active.Id, ended.Id], items.Select(i => i.Id).ToArray());
        Assert.Equal([PartnershipStatus.Active, PartnershipStatus.Ended], items.Select(i => i.Status).ToArray());
        Assert.Equal(["Second Test", "First Test"], items.Select(i => i.Partner.DisplayName).ToArray());
        Assert.Equal(active.ConversationId, items[0].ConversationId);
        Assert.Null(items[0].EndedAt);
        Assert.NotNull(items[1].EndedAt);
    }
}
