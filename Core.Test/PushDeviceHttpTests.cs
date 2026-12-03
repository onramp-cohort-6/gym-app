using System.Net;
using System.Text;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Phase 7 through the REAL <c>Core.Api</c> pipeline (see <see cref="ApiHost"/>): the four push-device routes
/// exist and demand a session. User-level rules are in <see cref="PushDeviceTests"/>.
/// </summary>
[Collection("Integration")]
public sealed class PushDeviceHttpTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>Every push-device route answers 401 without a session (and none is a 404, so the routes are mapped).</summary>
    [Fact]
    public async Task The_push_device_endpoints_require_a_session()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Client.GetAsync("/api/v1/account/push-devices")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(api, "/api/v1/account/push-devices", """{ "token": "t", "platform": "web" }""")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Client.DeleteAsync($"/api/v1/account/push-devices/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(api, "/api/v1/account/push-devices/test", "{}")).StatusCode);
    }

    private static Task<HttpResponseMessage> Post(ApiHost api, string url, string json) =>
        api.Client.PostAsync(url, new StringContent(json, Encoding.UTF8, "application/json"));
}
