using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// S1b: <c>GET /api/v1/me/policy</c> and the <c>Feature.Disabled</c> 403 through the real
/// <c>Core.Api</c> pipeline (see <see cref="ApiHost"/>). Inactive = the shipped default config
/// (Logging providers). Active = every provider switched on by configuration plus valid
/// integration settings saved through the real PUT /integrations endpoint — no code change.
/// </summary>
[Collection("Integration")]
public sealed class MePolicyHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly PasswordHasher StaticPasswordHasher = new();

    private static readonly string[] CapabilityNames =
    [
        "emailVerification", "mfaTotp", "mfaEmail", "mfaSms", "mfaWhatsApp", "mfaPush",
        "notificationEmail", "notificationSms", "notificationWhatsApp", "notificationPush",
        "securityAlertEmails", "invites", "sendTestEmail", "passwordResetEmail", "googleSignIn", "phoneVerification", "mfaResetEmail",
    ];

    [Fact]
    public async Task Policy_without_a_token_is_401()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        var response = await api.Client.GetAsync("/api/v1/me/policy");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Policy_with_inactive_services_returns_200_and_only_totp()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var token = await SeedUserAndTokenAsync();

        var response = await GetPolicyAsync(api, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        AssertPolicyShape(doc.RootElement, name => name == "mfaTotp", ["Totp"]);
    }

    [Fact]
    public async Task Policy_with_every_service_configured_and_valid_returns_everything_on()
    {
        var originals = await SnapshotIntegrationsAsync();
        try
        {
            await using var api = await ApiHost.StartAsync(
                pg.ConnectionString,
                ("Email__Provider", "Resend"), ("Sms__Provider", "Twilio"),
                ("WhatsApp__Provider", "Twilio"), ("Push__Provider", "Firebase"),
                ("GoogleSignIn__ClientId", "test-client.apps.googleusercontent.test"));

            var adminToken = await SeedUserAndTokenAsync(platformAdmin: true);
            await ConfigureIntegrationAsync(api, adminToken, "resend-email", "re_test_key", new { defaultFrom = "no-reply@test.local" });
            await ConfigureIntegrationAsync(api, adminToken, "twilio", "twilio-auth-token", new { accountSid = "ACtest", fromPhoneNumber = "+15550000000" });
            await ConfigureIntegrationAsync(api, adminToken, "firebase-push", "{\"type\":\"service_account\"}", new { projectId = "test-project" });

            var response = await GetPolicyAsync(api, await SeedUserAndTokenAsync());

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            AssertPolicyShape(doc.RootElement, _ => true, ["Totp", "Email", "Sms", "WhatsApp", "PushNotification"]);
        }
        finally
        {
            await RestoreIntegrationsAsync(originals);
        }
    }

    [Fact]
    public async Task Gated_endpoint_returns_403_Feature_Disabled_without_leaking_provider_details_when_inactive()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var token = await SeedUserAndTokenAsync();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/account/email/resend-verification");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await api.Client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var doc = JsonDocument.Parse(body);
        Assert.Equal("Feature.Disabled", doc.RootElement.GetProperty("code").GetString());
        Assert.False(doc.RootElement.GetProperty("status").GetBoolean());
        foreach (var forbidden in new[] { "resend", "twilio", "firebase", "apikey", "defaultfrom", "logging", "smtp" })
            Assert.DoesNotContain(forbidden, body, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Phase 6: both phone-confirmation endpoints answer 403 <c>Feature.Disabled</c> through the real pipeline while the SMS service is inactive.</summary>
    [Theory]
    [InlineData("send-code", null)]
    [InlineData("confirm", """{"code":"123456"}""")]
    public async Task Phone_confirmation_endpoints_return_403_Feature_Disabled_when_sms_is_inactive(string action, string? json)
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var token = await SeedUserAndTokenAsync();

        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/account/phone-numbers/{Guid.NewGuid()}/{action}")
        {
            Content = new StringContent(json ?? "{}", System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await api.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Feature.Disabled", doc.RootElement.GetProperty("code").GetString());
    }

    // ── helpers ─────────────────────────────────────────────────────────────

    private static void AssertPolicyShape(JsonElement envelope, Func<string, bool> expectedOn, string[] expectedChannels)
    {
        Assert.True(envelope.GetProperty("status").GetBoolean());
        var root = envelope.GetProperty("payload");
        Assert.Equal(["capabilities", "features", "mfaChannelRetiring", "mfaChannels", "mustVerifyEmail", "setupRequired"], root.EnumerateObject().Select(p => p.Name).Order());
        var caps = root.GetProperty("capabilities");
        Assert.Equal(CapabilityNames.Order(), caps.EnumerateObject().Select(p => p.Name).Order());
        foreach (var name in CapabilityNames)
            Assert.Equal(expectedOn(name), caps.GetProperty(name).GetBoolean());
        Assert.Equal(expectedChannels, root.GetProperty("mfaChannels").EnumerateArray().Select(e => e.GetString()));
    }

    private static Task<HttpResponseMessage> GetPolicyAsync(ApiHost api, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me/policy");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return api.Client.SendAsync(request);
    }

    private async Task ConfigureIntegrationAsync(ApiHost api, string adminToken, string code, string secret, object settings)
    {
        var id = await IntegrationIdAsync(code);
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/integrations/{id}")
        {
            Content = JsonContent.Create(new { isEnabled = true, secret, settingsJson = JsonSerializer.Serialize(settings) })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var response = await api.Client.SendAsync(request);
        Assert.True(response.IsSuccessStatusCode, $"{code}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }

    // Looked up in the database, not via GET /integrations: that endpoint decrypts every row, and rows
    // seeded by other tests are encrypted under a different data-protection application name.
    private async Task<Guid> IntegrationIdAsync(string code)
    {
        await using var db = SeedDb();
        return await db.AppIntegrations.Where(i => i.Code == code).Select(i => i.Id).SingleAsync();
    }

    private async Task<List<AppIntegration>> SnapshotIntegrationsAsync()
    {
        await using var db = SeedDb();
        return await db.AppIntegrations.AsNoTracking()
            .Where(i => i.Code == "resend-email" || i.Code == "twilio" || i.Code == "firebase-push").ToListAsync();
    }

    private async Task RestoreIntegrationsAsync(List<AppIntegration> originals)
    {
        await using var db = SeedDb();
        foreach (var original in originals)
        {
            var row = await db.AppIntegrations.SingleAsync(i => i.Id == original.Id);
            row.IsEnabled = original.IsEnabled;
            row.SecretEncrypted = original.SecretEncrypted;
            row.SettingsJson = original.SettingsJson;
        }
        await db.SaveChangesAsync();
    }

    private async Task<string> SeedUserAndTokenAsync(bool platformAdmin = false)
    {
        var id = Guid.NewGuid();
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(workspace);
            db.Users.Add(new User
            {
                Id = id, Email = $"http-{Uid()}@test.local", FirstName = "Http User",
                PasswordHash = StaticPasswordHasher.HashPassword("Str0ng!Passw0rd#1"),
                IsActive = true, EmailVerified = true, IsPlatformAdmin = platformAdmin,
                LastWorkspaceId = workspace.Id,
                Mfa = new MfaSettings { UserId = id },
                Notifications = new NotificationSettings { UserId = id },
            });
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = id, WorkspaceId = workspace.Id, RoleId = AdminRoleId,
                IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = AsAnon();
        var user = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(id) ?? throw new InvalidOperationException("seeded user missing");
        var issued = await ctx.Get<ITokenIssuanceService>().IssueAsync(user, workspace.Id);
        return issued.AccessToken;
    }
}
