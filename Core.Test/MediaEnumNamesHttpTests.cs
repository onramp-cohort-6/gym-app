using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Core.Test;

/// <summary>
/// The media routes send and accept <c>kind</c> and <c>status</c> as names, like every gym enum
/// (docs/gym/api-contract.md, Conventions). Checked through the real <c>Core.Api</c> host, so the JSON options apply.
/// </summary>
[Collection("Integration")]
public sealed class MediaEnumNamesHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string IntegrationCode = "cloudflare-storage";

    /// <summary>A status response carries <c>"kind": "Image"</c> and <c>"status": "Pending"</c>, not numbers.</summary>
    [Fact]
    public async Task A_media_status_response_carries_kind_and_status_as_names()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var (token, gymId, userId) = await SeedMemberAndTokenAsync();
        var assetId = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.MediaAssets.Add(new MediaAsset
            {
                Id = assetId, WorkspaceId = gymId, OwnerUserId = userId, Kind = MediaKind.Image, Status = MediaStatus.Pending,
                ObjectKey = $"media/{gymId:N}/{assetId:N}.webp", MimeType = "image/webp", SizeBytes = 1000, Width = 100, Height = 100,
            });
            await db.SaveChangesAsync();
        }

        var response = await SendAsync(api, token, HttpMethod.Get, $"/api/v1/media/{assetId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var payload = doc.RootElement.GetProperty("payload");
        Assert.Equal("Image", payload.GetProperty("kind").GetString());
        Assert.Equal("Pending", payload.GetProperty("status").GetString());
    }

    /// <summary>
    /// A create-upload request with <c>"kind": "Image"</c> is accepted. The R2 provider signs the upload URL locally,
    /// so a seeded integration row with throwaway values is enough; nothing is sent to R2. The row is restored afterwards.
    /// </summary>
    [Fact]
    public async Task A_create_upload_request_with_kind_as_a_name_is_accepted()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString, ("FileStorage__Provider", "Cloudflare"));
        var (token, _, _) = await SeedMemberAndTokenAsync();
        var protector = api.Services.GetRequiredService<IAppIntegrationSecretProtector>();

        string? oldSecret, oldSettings;
        bool oldEnabled;
        await using (var db = SeedDb())
        {
            var row = await db.AppIntegrations.SingleAsync(i => i.Code == IntegrationCode);
            (oldSecret, oldSettings, oldEnabled) = (row.SecretEncrypted, row.SettingsJson, row.IsEnabled);
            row.SecretEncrypted = protector.Encrypt("test-only-secret");
            row.SettingsJson = """{"accountId":"acc","bucketName":"bucket","accessKeyId":"key","publicBaseUrl":"https://cdn.example.com/files"}""";
            row.IsEnabled = true;
            await db.SaveChangesAsync();
        }

        try
        {
            var response = await SendAsync(api, token, HttpMethod.Post, "/api/v1/media/uploads",
                new { kind = "Image", mimeType = "image/webp", sizeBytes = 204800, width = 1080, height = 1440 });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var payload = doc.RootElement.GetProperty("payload");
            Assert.NotEqual(Guid.Empty, payload.GetProperty("id").GetGuid());
            Assert.False(string.IsNullOrEmpty(payload.GetProperty("uploadUrl").GetString()));
        }
        finally
        {
            await using var db = SeedDb();
            var row = await db.AppIntegrations.SingleAsync(i => i.Code == IntegrationCode);
            (row.SecretEncrypted, row.SettingsJson, row.IsEnabled) = (oldSecret, oldSettings, oldEnabled);
            await db.SaveChangesAsync();
        }
    }

    private static Task<HttpResponseMessage> SendAsync(ApiHost api, string token, HttpMethod method, string url, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return api.Client.SendAsync(request);
    }

    private async Task<(string Token, Guid GymId, Guid UserId)> SeedMemberAndTokenAsync()
    {
        var id = Guid.NewGuid();
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = "Asia/Riyadh" };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(gym);
            db.Users.Add(new User
            {
                Id = id, Email = $"media-{Uid()}@test.local", FirstName = "Member",
                PasswordHash = "x",
                IsActive = true, EmailVerified = true, LastWorkspaceId = gym.Id,
                Mfa = new MfaSettings { UserId = id },
                Notifications = new NotificationSettings { UserId = id },
            });
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = UserRoleId,
                IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = AsAnon();
        var user = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(id) ?? throw new InvalidOperationException("seeded user missing");
        var issued = await ctx.Get<ITokenIssuanceService>().IssueAsync(user, gym.Id);
        return (issued.AccessToken, gym.Id, id);
    }
}
