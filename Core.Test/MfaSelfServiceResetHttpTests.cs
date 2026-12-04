using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// The three public routes of the delayed MFA reset through the real <c>Core.Api</c> pipeline: no token needed, the shipped
/// Logging email provider means the request is refused with 403 <c>Feature.Disabled</c>, while status and cancel are never
/// capability-gated and answer an unknown token with the same generic 401.
/// </summary>
[Collection("Integration")]
public sealed class MfaSelfServiceResetHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>The request route is public; with email inactive (default config) it is 403 Feature.Disabled, and the public settings flag is false.</summary>
    [Fact]
    public async Task Request_is_public_and_refused_while_email_is_inactive()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        var response = await api.Client.PostAsJsonAsync("/api/v1/auth/mfa/reset/request", new { identifier = "someone@test.local" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Feature.Disabled", doc.RootElement.GetProperty("code").GetString());

        var settings = await api.Client.GetAsync("/api/v1/settings");
        Assert.Equal(HttpStatusCode.OK, settings.StatusCode);
        using var settingsDoc = JsonDocument.Parse(await settings.Content.ReadAsStringAsync());
        Assert.False(settingsDoc.RootElement.GetProperty("payload").GetProperty("mfaResetByEmail").GetBoolean());
    }

    /// <summary>Status and cancel are public and answer an unknown token with 401 MfaReset.InvalidToken; an empty token is a validation error.</summary>
    [Theory]
    [InlineData("status")]
    [InlineData("cancel")]
    public async Task Status_and_cancel_answer_an_unknown_token_with_the_same_401(string route)
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        var unknown = await api.Client.PostAsJsonAsync($"/api/v1/auth/mfa/reset/{route}", new { token = "not-a-real-token" });
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        using var doc = JsonDocument.Parse(await unknown.Content.ReadAsStringAsync());
        Assert.Equal("MfaReset.InvalidToken", doc.RootElement.GetProperty("code").GetString());

        var empty = await api.Client.PostAsJsonAsync($"/api/v1/auth/mfa/reset/{route}", new { token = "" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, empty.StatusCode);
    }
}
