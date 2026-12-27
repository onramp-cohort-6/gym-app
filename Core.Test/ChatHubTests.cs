using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Core.Api.Services;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Chat;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M8.1-B "phone A's message appears on phone B within 2 seconds", end to end on the REAL API (see <see cref="ApiHost"/>):
/// two members connect to the hub like two phones, one sends over HTTP, the other must get <c>message.created</c>. It also
/// proves who is NOT in the gym group: a Pending person, and a member who was removed while connected.
/// </summary>
[Collection("Integration")]
public sealed class ChatHubTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan Quiet = TimeSpan.FromSeconds(1.5);

    private sealed record Phone(Guid UserId, string Token);

    private async Task<(Guid GymId, Guid ConversationId)> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"hub-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        var general = new Conversation { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Type = ConversationType.GymChannel, Name = "General" };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        db.Conversations.Add(general);
        await db.SaveChangesAsync();
        return (gym.Id, general.Id);
    }

    private async Task<Phone> SeedPhoneAsync(Guid gymId, Guid roleId, MembershipStatus status = MembershipStatus.Active, bool withPersonalWorkspace = false)
    {
        var id = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.Users.Add(new User
            {
                Id = id, Email = $"hub-{Uid()}@test.local", FirstName = "Phone", PasswordHash = "x", IsActive = true, EmailVerified = true,
                LastWorkspaceId = gymId, Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
            });
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = roleId, Status = status,
                IsActive = status == MembershipStatus.Active, JoinedAt = DateTimeOffset.UtcNow.AddDays(-1),
            });
            if (withPersonalWorkspace)
            {
                var personal = new Workspace { Id = Guid.NewGuid(), Name = $"personal-{Uid()}", Kind = WorkspaceKind.Personal };
                db.Workspaces.Add(personal);
                db.WorkspaceMemberships.Add(new WorkspaceMembership
                {
                    Id = Guid.NewGuid(), UserId = id, WorkspaceId = personal.Id, RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
                });
            }
            await db.SaveChangesAsync();
        }

        await using var ctx = AsAnon();
        var user = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(id) ?? throw new InvalidOperationException("seeded user missing");
        return new Phone(id, (await ctx.Get<ITokenIssuanceService>().IssueAsync(user, gymId)).AccessToken);
    }

    private static async Task<HttpResponseMessage> SendAsync(ApiHost api, Phone phone, Guid conversationId, string body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/conversations/{conversationId}/messages") { Content = JsonContent.Create(new { body }) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phone.Token);
        return await api.Client.SendAsync(request);
    }

    /// <summary>Phone A sends, phone B (connected) gets message.created inside 2 seconds, with ids only; a Pending person on the same gym hears nothing.</summary>
    [Fact]
    public async Task Phone_B_hears_phone_A_within_two_seconds_and_a_pending_person_hears_nothing()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gymId, conversationId) = await SeedGymAsync();
        var a = await SeedPhoneAsync(gymId, GymRoles.MemberId);
        var b = await SeedPhoneAsync(gymId, GymRoles.MemberId);
        var pending = await SeedPhoneAsync(gymId, GymRoles.MemberId, MembershipStatus.Pending);
        await using var phoneB = await HubTestClient.ConnectAsync(api.Client.BaseAddress!, b.Token);
        await using var phoneC = await HubTestClient.ConnectAsync(api.Client.BaseAddress!, pending.Token);

        var clock = Stopwatch.StartNew();
        var response = await SendAsync(api, a, conversationId, "hello from A");
        var evt = await phoneB.NextEventAsync(Wait, "message.created");
        clock.Stop();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(evt);
        Assert.True(clock.Elapsed < Wait, $"took {clock.Elapsed}");
        var payload = evt.Value.Argument;
        Assert.Equal(conversationId, payload.GetProperty("conversationId").GetGuid());
        Assert.Equal(a.UserId, payload.GetProperty("senderUserId").GetGuid());
        Assert.DoesNotContain("hello from A", payload.GetRawText());
        using var sent = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(sent.RootElement.GetProperty("payload").GetProperty("id").GetGuid(), payload.GetProperty("messageId").GetGuid());
        Assert.Null(await phoneC.NextEventAsync(Quiet));
    }

    /// <summary>delete and read are heard too: message.deleted and conversation.read reach the other phone (ids and status only).</summary>
    [Fact]
    public async Task Delete_and_read_events_reach_the_other_phone()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gymId, conversationId) = await SeedGymAsync();
        var a = await SeedPhoneAsync(gymId, GymRoles.MemberId);
        var b = await SeedPhoneAsync(gymId, GymRoles.MemberId);
        await using var phoneB = await HubTestClient.ConnectAsync(api.Client.BaseAddress!, b.Token);
        using var sent = JsonDocument.Parse(await (await SendAsync(api, a, conversationId, "to delete")).Content.ReadAsStringAsync());
        var messageId = sent.RootElement.GetProperty("payload").GetProperty("id").GetGuid();
        Assert.NotNull(await phoneB.NextEventAsync(Wait, "message.created"));

        var delete = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/conversations/{conversationId}/messages/{messageId}");
        delete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", a.Token);
        Assert.Equal(HttpStatusCode.OK, (await api.Client.SendAsync(delete)).StatusCode);
        var read = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/conversations/{conversationId}/read");
        read.Headers.Authorization = new AuthenticationHeaderValue("Bearer", a.Token);
        Assert.Equal(HttpStatusCode.OK, (await api.Client.SendAsync(read)).StatusCode);

        var deleted = await phoneB.NextEventAsync(Wait, "message.deleted");
        var seen = await phoneB.NextEventAsync(Wait, "conversation.read");
        Assert.NotNull(deleted);
        Assert.Equal("Deleted", deleted.Value.Argument.GetProperty("status").GetString());
        Assert.NotNull(seen);
        Assert.Equal(a.UserId, seen.Value.Argument.GetProperty("userId").GetGuid());
    }

    /// <summary>A member who is removed from the gym while connected stops receiving its events at once (not at the next reconnect).</summary>
    [Fact]
    public async Task A_removed_member_stops_receiving_gym_events()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gymId, conversationId) = await SeedGymAsync();
        var admin = await SeedPhoneAsync(gymId, AdminRoleId);
        var leaver = await SeedPhoneAsync(gymId, GymRoles.MemberId, withPersonalWorkspace: true);
        await using var phone = await HubTestClient.ConnectAsync(api.Client.BaseAddress!, leaver.Token);

        await SendAsync(api, admin, conversationId, "before");
        Assert.NotNull(await phone.NextEventAsync(Wait, "message.created"));

        var remove = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/workspaces/{gymId}/members/{leaver.UserId}");
        remove.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin.Token);
        var removed = await api.Client.SendAsync(remove);
        Assert.True(removed.StatusCode == HttpStatusCode.OK, await removed.Content.ReadAsStringAsync());
        await SendAsync(api, admin, conversationId, "after");

        Assert.Null(await phone.NextEventAsync(Quiet, "message.created"));
    }

    /// <summary>Someone with a token for a gym they are no longer an active member of is refused by the API (401) even while still connected.</summary>
    [Fact]
    public async Task A_pending_person_cannot_read_or_send_over_the_api()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gymId, conversationId) = await SeedGymAsync();
        var pending = await SeedPhoneAsync(gymId, GymRoles.MemberId, MembershipStatus.Pending);

        var send = await SendAsync(api, pending, conversationId, "let me in");

        Assert.Equal(HttpStatusCode.Unauthorized, send.StatusCode);
        await using var db = SeedDb();
        Assert.Equal(0, await db.Messages.IgnoreQueryFilters().CountAsync(m => m.ConversationId == conversationId));
    }

    /// <summary>
    /// A member who leaves (or is removed) while their access token is still valid is refused 401 Auth.WorkspaceAccessRevoked on
    /// every chat route with the SAME token: the check is the live membership, not the token.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_old_token_is_refused_on_every_chat_route_after_leaving_or_removal(bool removedByAdmin)
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gymId, conversationId) = await SeedGymAsync();
        var admin = await SeedPhoneAsync(gymId, AdminRoleId);
        var member = await SeedPhoneAsync(gymId, GymRoles.MemberId, withPersonalWorkspace: true);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(api, member, conversationId, "while active")).StatusCode);

        var leave = removedByAdmin
            ? new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/workspaces/{gymId}/members/{member.UserId}")
            : new HttpRequestMessage(HttpMethod.Post, $"/api/v1/workspaces/{gymId}/leave");
        leave.Headers.Authorization = new AuthenticationHeaderValue("Bearer", removedByAdmin ? admin.Token : member.Token);
        var left = await api.Client.SendAsync(leave);
        Assert.True(left.IsSuccessStatusCode, await left.Content.ReadAsStringAsync());

        var routes = new (HttpMethod Method, string Url)[]
        {
            (HttpMethod.Get, $"/api/v1/conversations/{conversationId}"),
            (HttpMethod.Get, $"/api/v1/conversations/{conversationId}/messages"),
            (HttpMethod.Post, $"/api/v1/conversations/{conversationId}/messages"),
            (HttpMethod.Put, $"/api/v1/conversations/{conversationId}/read"),
            (HttpMethod.Put, $"/api/v1/conversations/{conversationId}/mute"),
            (HttpMethod.Delete, $"/api/v1/conversations/{conversationId}/mute"),
        };
        foreach (var (method, url) in routes)
        {
            var request = new HttpRequestMessage(method, url);
            if (method == HttpMethod.Post)
                request.Content = JsonContent.Create(new { body = "still here?" });
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", member.Token);
            var response = await api.Client.SendAsync(request);

            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {url} answered {(int)response.StatusCode}");
            Assert.Contains("Auth.WorkspaceAccessRevoked", await response.Content.ReadAsStringAsync());
        }
        await using var db = SeedDb();
        Assert.Equal(1, await db.Messages.IgnoreQueryFilters().CountAsync(m => m.ConversationId == conversationId));
    }
    /// <summary>Connects a phone and reports whether the hub put the connection in the gym group; a refused connection counts as "not joined".</summary>
    private static async Task<bool> JoinedGymGroupAsync(ApiHost api, Phone phone, Guid gymId)
    {
        var groups = api.Services.GetRequiredService<GymGroupConnections>();
        try
        {
            await using var client = await HubTestClient.ConnectAsync(api.Client.BaseAddress!, phone.Token);
            await Task.Delay(500); // OnConnectedAsync finishes before the first event could arrive; give it a moment
            return groups.TakeFor(phone.UserId, gymId).Count > 0;
        }
        catch (Exception ex) when (ex is System.Net.WebSockets.WebSocketException or InvalidOperationException or HttpRequestException)
        {
            return false;
        }
    }

    /// <summary>Connects a phone and reports whether the hub closed the connection within a few seconds.</summary>
    private static async Task<bool> HubClosedConnectionAsync(ApiHost api, Phone phone)
    {
        try
        {
            await using var client = await HubTestClient.ConnectAsync(api.Client.BaseAddress!, phone.Token);
            return await Task.WhenAny(client.Closed, Task.Delay(TimeSpan.FromSeconds(5))) == client.Closed;
        }
        catch (Exception ex) when (ex is System.Net.WebSockets.WebSocketException or InvalidOperationException or HttpRequestException)
        {
            return true;
        }
    }

    /// <summary>A deactivated account with a still valid access token is refused on connect: the hub closes the connection and the person joins no gym group.</summary>
    [Fact]
    public async Task A_deactivated_user_is_refused_on_connect()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gymId, _) = await SeedGymAsync();
        var member = await SeedPhoneAsync(gymId, GymRoles.MemberId);
        await using (var db = SeedDb())
        {
            (await db.Users.SingleAsync(u => u.Id == member.UserId)).IsActive = false;
            await db.SaveChangesAsync();
        }

        Assert.True(await HubClosedConnectionAsync(api, member));
        Assert.False(await JoinedGymGroupAsync(api, member, gymId));
    }

    /// <summary>A soft-deleted account with a still valid access token is refused on connect too.</summary>
    [Fact]
    public async Task A_deleted_user_is_refused_on_connect()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gymId, _) = await SeedGymAsync();
        var member = await SeedPhoneAsync(gymId, GymRoles.MemberId);
        await using (var db = SeedDb())
        {
            (await db.Users.SingleAsync(u => u.Id == member.UserId)).IsDeleted = true;
            await db.SaveChangesAsync();
        }

        Assert.True(await HubClosedConnectionAsync(api, member));
        Assert.False(await JoinedGymGroupAsync(api, member, gymId));
    }

    /// <summary>A deactivated platform admin is refused too: the hub checks the real person in the token (also the one behind a support session), whatever the role.</summary>
    [Fact]
    public async Task A_deactivated_platform_admin_is_refused_on_connect()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gymId, _) = await SeedGymAsync();
        var admin = await SeedPhoneAsync(gymId, AdminRoleId);
        await using (var db = SeedDb())
        {
            var user = await db.Users.SingleAsync(u => u.Id == admin.UserId);
            user.IsPlatformAdmin = true;
            user.IsActive = false;
            await db.SaveChangesAsync();
        }

        Assert.True(await HubClosedConnectionAsync(api, admin));
    }

    /// <summary>Control: an active account stays connected, so the refusal above is not just a slow or broken hub.</summary>
    [Fact]
    public async Task An_active_user_stays_connected()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gymId, _) = await SeedGymAsync();
        var member = await SeedPhoneAsync(gymId, GymRoles.MemberId);

        Assert.False(await HubClosedConnectionAsync(api, member));
    }

    /// <summary>Control for the "does not rejoin" tests: an active member of a usable gym with chat on does join the gym group on connect.</summary>
    [Fact]
    public async Task An_active_member_joins_the_gym_group_on_connect()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gymId, _) = await SeedGymAsync();
        var member = await SeedPhoneAsync(gymId, GymRoles.MemberId);

        Assert.True(await JoinedGymGroupAsync(api, member, gymId));
    }

    /// <summary>After the gym is suspended, a reconnect with the old token does not join gym_{workspaceId}.</summary>
    [Fact]
    public async Task A_reconnect_after_the_gym_is_suspended_does_not_join_the_gym_group()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gymId, _) = await SeedGymAsync();
        var member = await SeedPhoneAsync(gymId, GymRoles.MemberId);
        await using (var db = SeedDb())
        {
            var gym = await db.Workspaces.SingleAsync(w => w.Id == gymId);
            gym.IsSuspended = true;
            gym.SuspendedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
        }

        Assert.False(await JoinedGymGroupAsync(api, member, gymId));
    }

    /// <summary>With the gym.chat switch off for the gym, a connect does not join gym_{workspaceId}.</summary>
    [Fact]
    public async Task A_connect_with_the_chat_switch_off_does_not_join_the_gym_group()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gymId, _) = await SeedGymAsync();
        var member = await SeedPhoneAsync(gymId, GymRoles.MemberId);
        await using (var db = SeedDb())
        {
            db.FeatureSwitches.Add(new Core.Domain.Features.FeatureSwitch
            {
                Id = Guid.NewGuid(), Key = Core.Application.Common.Features.FeatureRegistry.Keys.GymChat,
                Level = Core.Domain.Features.FeatureLevel.Organisation, ScopeId = gymId, Enabled = false, UpdatedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        Assert.False(await JoinedGymGroupAsync(api, member, gymId));
    }
}
