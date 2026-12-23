using System.Text.Json;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// The ER v4.2 contract fields and the join approval stubs appear in <c>/openapi/v1.json</c>, so the generated clients
/// pick them up: best streak on <c>/me/points</c>, original points and multiplier on point transactions,
/// <c>requiresApproval</c> on the join preview, the four membership states, the join-request routes (M1), and the media
/// size on posts (M7).
/// </summary>
[Collection("Integration")]
public sealed class GymStubDocumentTests(PgContainerFixture fixture) : IntegrationTestBase(fixture)
{
    private const string M1 = "M1 Identity and gyms";

    private readonly string _connectionString = fixture.ConnectionString;

    /// <summary><c>/me/points</c> carries <c>bestStreakWeeks</c>, a required integer next to <c>streakWeeks</c>.</summary>
    [Fact]
    public async Task Points_summary_has_best_streak_weeks()
    {
        using var doc = await GetDocumentAsync();
        var schema = Schemas(doc).GetProperty("PointsSummaryDto");

        Assert.Contains("integer", TypeNames(schema.GetProperty("properties").GetProperty("bestStreakWeeks")));
        Assert.Contains("bestStreakWeeks", schema.GetProperty("required").EnumerateArray().Select(e => e.GetString()));
    }

    /// <summary>A point transaction carries nullable <c>originalPoints</c> (integer) and <c>multiplier</c> (number).</summary>
    [Fact]
    public async Task Point_transaction_has_original_points_and_multiplier()
    {
        using var doc = await GetDocumentAsync();
        var properties = Schemas(doc).GetProperty("PointTransactionDto").GetProperty("properties");

        var original = TypeNames(properties.GetProperty("originalPoints"));
        Assert.Contains("integer", original);
        Assert.Contains("null", original);
        var multiplier = TypeNames(properties.GetProperty("multiplier"));
        Assert.Contains("number", multiplier);
        Assert.Contains("null", multiplier);
    }

    /// <summary>A post carries <c>mediaWidth</c> and <c>mediaHeight</c>, nullable integers (null while there is no <c>mediaUrl</c>).</summary>
    [Fact]
    public async Task Post_has_nullable_media_width_and_height()
    {
        using var doc = await GetDocumentAsync();
        var properties = Schemas(doc).GetProperty("PostDto").GetProperty("properties");

        foreach (var name in new[] { "mediaWidth", "mediaHeight" })
        {
            var types = TypeNames(properties.GetProperty(name));
            Assert.Contains("integer", types);
            Assert.Contains("null", types);
        }
    }

    /// <summary>The join preview carries <c>requiresApproval</c>, and a membership has the four ER v4.2 states as names.</summary>
    [Fact]
    public async Task Join_preview_and_membership_states_follow_join_approval()
    {
        using var doc = await GetDocumentAsync();
        var schemas = Schemas(doc);

        Assert.Contains("boolean", TypeNames(schemas.GetProperty("JoinPreviewDto").GetProperty("properties").GetProperty("requiresApproval")));
        Assert.Equal(["Pending", "Active", "Rejected", "Left"],
            schemas.GetProperty("GymMemberStatus").GetProperty("enum").EnumerateArray().Select(e => e.GetString()!).ToArray());
    }

    /// <summary>
    /// The join-request list and the approve and reject routes are M1 stubs; approve and reject list their error codes.
    /// </summary>
    [Theory]
    [InlineData("/api/v1/gyms/mine/join-requests", "get", false)]
    [InlineData("/api/v1/gyms/mine/members/{userId}/approve", "post", true)]
    [InlineData("/api/v1/gyms/mine/members/{userId}/reject", "post", true)]
    public async Task Join_request_routes_are_m1_stubs(string path, string method, bool listsErrors)
    {
        using var doc = await GetDocumentAsync();
        var operation = doc.RootElement.GetProperty("paths").GetProperty(path).GetProperty(method);

        Assert.True(operation.GetProperty("x-stub").GetBoolean());
        Assert.Equal([M1], operation.GetProperty("tags").EnumerateArray().Select(t => t.GetString()!).ToArray());
        if (listsErrors)
        {
            Assert.Equal(["Member.NotFound", "Member.NotPending"],
                operation.GetProperty("x-error-codes").EnumerateArray().Select(e => e.GetString()!).ToArray());
        }
    }

    private static JsonElement Schemas(JsonDocument doc) => doc.RootElement.GetProperty("components").GetProperty("schemas");

    /// <summary>The <c>type</c> of a schema as a list, whether it is written as one name or as an array of names.</summary>
    private static string[] TypeNames(JsonElement schema)
    {
        var type = schema.GetProperty("type");
        return type.ValueKind == JsonValueKind.Array ? type.EnumerateArray().Select(t => t.GetString()!).ToArray() : [type.GetString()!];
    }

    private async Task<JsonDocument> GetDocumentAsync()
    {
        await using var api = await ApiHost.StartAsync(_connectionString, [("Swagger__Enabled", "true")]);
        return JsonDocument.Parse(await api.Client.GetStringAsync("/openapi/v1.json"));
    }
}
