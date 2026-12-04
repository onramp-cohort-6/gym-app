using System.Text.Json;
using Core.Application.Features.Policy.Queries.GetMyPolicy;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>S1: <c>GET /api/v1/me/policy</c> — capability map + usable MFA channels, both service states.</summary>
[Collection("Integration")]
public sealed class MePolicyTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly string[] ExpectedNames =
    [
        "emailVerification", "mfaTotp", "mfaEmail", "mfaSms", "mfaWhatsApp", "mfaPush",
        "notificationEmail", "notificationSms", "notificationWhatsApp", "notificationPush",
        "securityAlertEmails", "invites", "sendTestEmail", "passwordResetEmail", "googleSignIn", "phoneVerification", "mfaResetEmail",
    ];

    [Fact]
    public async Task Policy_with_inactive_services_only_enables_totp()
    {
        await using var ctx = AsWithInactiveServices(await SeedUserIdAsync());
        var result = await ctx.Sender.Send(new GetMyPolicyQuery());

        Assert.True(result.IsSuccess, result.Error?.Message);
        var json = JsonSerializer.Serialize(result.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        using var doc = JsonDocument.Parse(json);
        var caps = doc.RootElement.GetProperty("capabilities");

        Assert.Equal(ExpectedNames.OrderBy(x => x), caps.EnumerateObject().Select(p => p.Name).OrderBy(x => x));
        foreach (var name in ExpectedNames)
            Assert.Equal(name == "mfaTotp", caps.GetProperty(name).GetBoolean());
        Assert.Equal(["Totp"], doc.RootElement.GetProperty("mfaChannels").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task Policy_with_active_services_enables_everything()
    {
        await using var ctx = As(await SeedUserIdAsync());
        var result = await ctx.Sender.Send(new GetMyPolicyQuery());

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.All(ExpectedNames, n => Assert.True(result.Value!.Capabilities[n], n));
        Assert.Equal(["Totp", "Email", "Sms", "WhatsApp", "PushNotification"], result.Value!.MfaChannels);
    }

    private async Task<Guid> SeedUserIdAsync()
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.Users.Add(new Core.Domain.Identity.User
        {
            Id = id, Email = $"pol-{Uid()}@test.local", FirstName = "P", PasswordHash = "x", IsActive = true,
            Mfa = new Core.Domain.Identity.MfaSettings { UserId = id },
            Notifications = new Core.Domain.Identity.NotificationSettings { UserId = id },
        });
        await db.SaveChangesAsync();
        return id;
    }
}
