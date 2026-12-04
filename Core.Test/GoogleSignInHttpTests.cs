using System.Net;
using System.Text;
using System.Text.Json;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Phase 9 through the REAL <c>Core.Api</c> pipeline (see <see cref="ApiHost"/>), with the REAL token validator:
/// the shipped default (no client id) leaves Google fully off, a configured client id switches the public flag on,
/// and a token that is not genuinely Google's is a 401 over HTTP. Routes, model binding, the rate-limit attribute and
/// the capability gate are exercised here; the user-level rules are in <see cref="GoogleSignInTests"/>.
/// </summary>
[Collection("Integration")]
public sealed class GoogleSignInHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>Default configuration: the public flag is false, no client id is exposed, and both Google endpoints answer 403 Feature.Disabled.</summary>
    [Fact]
    public async Task With_no_client_id_google_is_fully_off_over_http()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        var settings = await api.Client.GetAsync("/api/v1/settings");
        Assert.Equal(HttpStatusCode.OK, settings.StatusCode);
        using var doc = JsonDocument.Parse(await settings.Content.ReadAsStringAsync());
        var payload = doc.RootElement.GetProperty("payload");
        Assert.False(payload.GetProperty("googleSignIn").GetBoolean());
        Assert.Equal(JsonValueKind.Null, payload.GetProperty("googleClientId").ValueKind);

        var signIn = await Post(api, "/api/v1/auth/external/google", """{ "idToken": "anything", "nonce": "test-nonce-0123456789abcdef" }""");
        Assert.Equal(HttpStatusCode.Forbidden, signIn.StatusCode);
        Assert.Equal("Feature.Disabled", await CodeOf(signIn));
    }

    /// <summary>With a client id configured the public flag turns on and exposes the (public) client id; a token that is not Google's is 401.</summary>
    [Fact]
    public async Task With_a_client_id_the_flag_is_on_and_a_forged_token_is_a_401()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString, ("GoogleSignIn__ClientId", "http-test.apps.googleusercontent.test"));

        var settings = await api.Client.GetAsync("/api/v1/settings");
        using var doc = JsonDocument.Parse(await settings.Content.ReadAsStringAsync());
        var payload = doc.RootElement.GetProperty("payload");
        Assert.True(payload.GetProperty("googleSignIn").GetBoolean());
        Assert.Equal("http-test.apps.googleusercontent.test", payload.GetProperty("googleClientId").GetString());

        var forged = await Post(api, "/api/v1/auth/external/google", """{ "idToken": "forged", "nonce": "test-nonce-0123456789abcdef" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, forged.StatusCode);
        Assert.Equal("Auth.InvalidExternalToken", await CodeOf(forged));

        var empty = await Post(api, "/api/v1/auth/external/google", """{ "idToken": "", "nonce": "test-nonce-0123456789abcdef" }""");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, empty.StatusCode);
    }

    /// <summary>Connected accounts is for signed-in users only.</summary>
    [Fact]
    public async Task The_account_endpoints_require_a_session()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Client.GetAsync("/api/v1/account/external-logins")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(api, "/api/v1/account/external-logins/google", """{ "idToken": "x" }""")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Client.DeleteAsync("/api/v1/account/external-logins/google")).StatusCode);
    }

    private static Task<HttpResponseMessage> Post(ApiHost api, string url, string json) =>
        api.Client.PostAsync(url, new StringContent(json, Encoding.UTF8, "application/json"));

    private static async Task<string?> CodeOf(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("code").GetString();
    }
}
