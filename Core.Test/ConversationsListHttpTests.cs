using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Chat;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>M8.2-B the chats list, the badge and one conversation through the REAL API (routing, auth, feature gate, JSON).</summary>
[Collection("Integration")]
public sealed class ConversationsListHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<(Guid GymId, Guid GeneralId)> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"http-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        var general = new Conversation { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Type = ConversationType.GymChannel, Name = "General" };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        db.Conversations.Add(general);
        await db.SaveChangesAsync();
        return (gym.Id, general.Id);
    }

    private async Task<(Guid UserId, string Token)> SeedPhoneAsync(Guid gymId, MembershipStatus status = MembershipStatus.Active)
    {
        var id = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.Users.Add(new User
            {
                Id = id, Email = $"http-{Uid()}@test.local", FirstName = "Phone", PasswordHash = "x", IsActive = true, EmailVerified = true,
                LastWorkspaceId = gymId, Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
            });
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = GymRoles.MemberId, Status = status,
                IsActive = status == MembershipStatus.Active, JoinedAt = DateTimeOffset.UtcNow.AddDays(-1),
                LeftAt = status == MembershipStatus.Left ? DateTimeOffset.UtcNow : null,
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = AsAnon();
        var user = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(id) ?? throw new InvalidOperationException("seeded user missing");
        return (id, (await ctx.Get<ITokenIssuanceService>().IssueAsync(user, gymId)).AccessToken);
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> GetAsync(ApiHost api, string token, string url)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await api.Client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, JsonDocument.Parse(text).RootElement.Clone());
    }

    /// <summary>
    /// The list answers General with its id, the badge answers a number (the word "unread-count" is not read as a conversation
    /// id), and the General id answers the conversation.
    /// </summary>
    [Fact]
    public async Task The_list_the_badge_and_one_conversation_answer_over_http()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gymId, generalId) = await SeedGymAsync();
        var phone = await SeedPhoneAsync(gymId);

        var list = await GetAsync(api, phone.Token, "/api/v1/conversations");
        var badge = await GetAsync(api, phone.Token, "/api/v1/conversations/unread-count");
        var one = await GetAsync(api, phone.Token, $"/api/v1/conversations/{generalId}");
        var directOnly = await GetAsync(api, phone.Token, "/api/v1/conversations?type=Direct");

        Assert.Equal(HttpStatusCode.OK, list.Status);
        var item = list.Body.GetProperty("payload").GetProperty("items")[0];
        Assert.Equal(generalId, item.GetProperty("id").GetGuid());
        Assert.Equal("General", item.GetProperty("type").ToString());
        Assert.Equal(HttpStatusCode.OK, badge.Status);
        Assert.Equal(0, badge.Body.GetProperty("payload").GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.OK, one.Status);
        Assert.Equal(generalId, one.Body.GetProperty("payload").GetProperty("id").GetGuid());
        Assert.Equal(0, directOnly.Body.GetProperty("payload").GetProperty("items").GetArrayLength());
    }

    /// <summary>Pending, Left and Rejected people are refused 401 on both list routes.</summary>
    [Theory]
    [InlineData(MembershipStatus.Pending)]
    [InlineData(MembershipStatus.Left)]
    [InlineData(MembershipStatus.Rejected)]
    public async Task A_person_who_is_not_an_active_member_is_refused(MembershipStatus status)
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gymId, _) = await SeedGymAsync();
        var phone = await SeedPhoneAsync(gymId, status);

        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync(api, phone.Token, "/api/v1/conversations")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync(api, phone.Token, "/api/v1/conversations/unread-count")).Status);
    }

    /// <summary>With gym.chat off both list routes answer 403 Feature.Disabled.</summary>
    [Fact]
    public async Task The_feature_switch_closes_both_list_routes()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (gymId, _) = await SeedGymAsync();
        var phone = await SeedPhoneAsync(gymId);
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymChat, false);
        try
        {
            var list = await GetAsync(api, phone.Token, "/api/v1/conversations");
            var badge = await GetAsync(api, phone.Token, "/api/v1/conversations/unread-count");

            Assert.Equal(HttpStatusCode.Forbidden, list.Status);
            Assert.Equal(HttpStatusCode.Forbidden, badge.Status);
            Assert.Contains("Feature.Disabled", list.Body.ToString());
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    /// <summary>Without a token the list routes are 401.</summary>
    [Fact]
    public async Task A_missing_token_is_refused()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Client.GetAsync("/api/v1/conversations")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Client.GetAsync("/api/v1/conversations/unread-count")).StatusCode);
    }
}
