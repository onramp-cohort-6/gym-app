using System.Net;
using System.Text.Json;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// The gym discovery contract (M1.21-A) as the generated clients read it, and which of its stubs need no account.
/// Read through the real <c>Core.Api</c> host.
/// </summary>
[Collection("Integration")]
public sealed class GymDiscoveryContractTests(PgContainerFixture fixture) : IntegrationTestBase(fixture)
{
    private readonly string _connectionString = fixture.ConnectionString;

    /// <summary>Every discovery route still to be built is in the document, marked as a stub and tagged M1.</summary>
    [Theory]
    [InlineData("/api/v1/gyms/mine/blocks", "get")]
    [InlineData("/api/v1/gyms/mine/blocks/{userId}", "put")]
    [InlineData("/api/v1/gyms/mine/blocks/{userId}", "delete")]
    public async Task Discovery_routes_are_m1_stubs(string path, string method)
    {
        await using var api = await ApiHost.StartAsync(_connectionString, [("Swagger__Enabled", "true")]);
        using var doc = JsonDocument.Parse(await api.Client.GetStringAsync("/openapi/v1.json"));

        var operation = doc.RootElement.GetProperty("paths").GetProperty(path).GetProperty(method);

        Assert.True(operation.GetProperty("x-stub").GetBoolean());
        Assert.Equal(["M1 Identity and gyms"], operation.GetProperty("tags").EnumerateArray().Select(t => t.GetString()!).ToArray());
    }

    /// <summary>The join request, listing and directory routes are built: in the document, tagged M1 and no longer marked as stubs.</summary>
    [Theory]
    [InlineData("/api/v1/me/join-requests", "get")]
    [InlineData("/api/v1/me/join-requests", "post")]
    [InlineData("/api/v1/me/join-requests/{id}", "delete")]
    [InlineData("/api/v1/gyms/mine/listing", "get")]
    [InlineData("/api/v1/gyms/mine/listing", "put")]
    [InlineData("/api/v1/directory/options", "get")]
    [InlineData("/api/v1/directory/gyms", "get")]
    [InlineData("/api/v1/directory/gyms/{gymId}", "get")]
    public async Task Built_routes_are_real(string path, string method)
    {
        await using var api = await ApiHost.StartAsync(_connectionString, [("Swagger__Enabled", "true")]);
        using var doc = JsonDocument.Parse(await api.Client.GetStringAsync("/openapi/v1.json"));

        var operation = doc.RootElement.GetProperty("paths").GetProperty(path).GetProperty(method);

        Assert.False(operation.TryGetProperty("x-stub", out var stub) && stub.GetBoolean());
        Assert.Equal(["M1 Identity and gyms"], operation.GetProperty("tags").EnumerateArray().Select(t => t.GetString()!).ToArray());
    }

    /// <summary>The public profile has exactly the public fields: a new one has to be added here on purpose.</summary>
    [Fact]
    public async Task The_public_profile_has_exactly_the_public_fields()
    {
        await using var api = await ApiHost.StartAsync(_connectionString, [("Swagger__Enabled", "true")]);
        using var doc = JsonDocument.Parse(await api.Client.GetStringAsync("/openapi/v1.json"));

        var fields = doc.RootElement.GetProperty("components").GetProperty("schemas").GetProperty("DirectoryGymDto")
            .GetProperty("properties").EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray();

        Assert.Equal(
            ["address", "amenities", "area", "city", "description", "gymId", "latitude", "logoUrl", "longitude", "name", "openingHours", "phone"],
            fields);
    }

    /// <summary>The directory answers without a token; the join requests, listing and block routes do not.</summary>
    [Theory]
    [InlineData("/api/v1/directory/options", HttpStatusCode.OK)]
    [InlineData("/api/v1/directory/gyms?search=cedar", HttpStatusCode.OK)]
    [InlineData("/api/v1/directory/gyms/6a1d0000-0000-4000-8000-000000000001", HttpStatusCode.NotFound)]
    [InlineData("/api/v1/me/join-requests", HttpStatusCode.Unauthorized)]
    [InlineData("/api/v1/gyms/mine/listing", HttpStatusCode.Unauthorized)]
    [InlineData("/api/v1/gyms/mine/blocks", HttpStatusCode.Unauthorized)]
    public async Task Only_the_directory_is_anonymous(string url, HttpStatusCode expected)
    {
        await using var api = await ApiHost.StartAsync(_connectionString, [("Stubs__Enabled", "true")]);

        var response = await api.Client.GetAsync(url);

        Assert.Equal(expected, response.StatusCode);
    }
}
