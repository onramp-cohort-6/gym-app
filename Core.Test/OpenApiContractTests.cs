using System.Text.Json;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// The OpenAPI document is ready for client generation (Dart S0.3, TypeScript S0.4): version 3.1, numbers
/// described as numbers, typed responses on the notification inbox, gym and media routes, notifications in M10,
/// and a unique, stable <c>operationId</c> on every operation. Read through the real <c>Core.Api</c> host.
/// </summary>
[Collection("Integration")]
public sealed class OpenApiContractTests(PgContainerFixture fixture) : IntegrationTestBase(fixture)
{
    private const string M10 = "M10 Notifications and Comeback";

    private readonly string _connectionString = fixture.ConnectionString;

    /// <summary>The document is OpenAPI 3.1, the version the client generators read.</summary>
    [Fact]
    public async Task The_document_is_openapi_3_1()
    {
        using var doc = await GetDocumentAsync();

        Assert.StartsWith("3.1.", doc.RootElement.GetProperty("openapi").GetString());
    }

    /// <summary>
    /// No schema lists <c>string</c> next to <c>integer</c> or <c>number</c>, and a numeric DTO field is a plain
    /// integer without the digit pattern.
    /// </summary>
    [Fact]
    public async Task Numbers_are_described_as_numbers_only()
    {
        using var doc = await GetDocumentAsync();

        var mixed = new List<string>();
        CollectMixedNumberTypes(doc.RootElement, "#", mixed);
        Assert.Empty(mixed);

        var multiplier = doc.RootElement.GetProperty("components").GetProperty("schemas")
            .GetProperty("ActiveDoubleWindowDto").GetProperty("properties").GetProperty("multiplier");
        Assert.Equal("integer", multiplier.GetProperty("type").GetString());
        Assert.False(multiplier.TryGetProperty("pattern", out _));
    }

    /// <summary>
    /// The notification inbox, gym and media actions declare their envelope as the 200 response, and the member
    /// and staff notification routes carry the M10 tag.
    /// </summary>
    [Theory]
    [InlineData("/api/v1/Notifications", "get", "BaseResponseOfNotificationPageResponse", M10)]
    [InlineData("/api/v1/Notifications/unread-count", "get", "BaseResponseOfint", M10)]
    [InlineData("/api/v1/Notifications/{id}/read", "put", "BaseResponse", M10)]
    [InlineData("/api/v1/Notifications/read-all", "put", "BaseResponse", M10)]
    [InlineData("/api/v1/Notifications/{id}/archive", "put", "BaseResponse", M10)]
    [InlineData("/api/v1/Notifications/{id}", "delete", "BaseResponse", M10)]
    [InlineData("/api/v1/Gyms/join", "post", "BaseResponseOfGuid", "M1 Identity and gyms")]
    [InlineData("/api/v1/Gyms/mine/join-code/regenerate", "post", "BaseResponseOfJoinCodeDto", "M1 Identity and gyms")]
    [InlineData("/api/v1/Media/uploads", "post", "BaseResponseOfMediaUploadDto", "M7 Social feed")]
    [InlineData("/api/v1/Media/{id}/uploaded", "post", "BaseResponseOfMediaStatusDto", "M7 Social feed")]
    [InlineData("/api/v1/Media/{id}", "get", "BaseResponseOfMediaStatusDto", "M7 Social feed")]
    public async Task Inbox_gym_and_media_routes_declare_their_envelope(string path, string method, string schema, string tag)
    {
        using var doc = await GetDocumentAsync();

        var operation = doc.RootElement.GetProperty("paths").GetProperty(path).GetProperty(method);
        var reference = operation.GetProperty("responses").GetProperty("200").GetProperty("content")
            .GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString();
        Assert.Equal($"#/components/schemas/{schema}", reference);
        Assert.Equal([tag], operation.GetProperty("tags").EnumerateArray().Select(t => t.GetString()!).ToArray());
    }

    /// <summary>The staff notification routes (NotificationsAdmin) are tagged M10 as well.</summary>
    [Fact]
    public async Task Staff_notification_routes_are_tagged_m10()
    {
        using var doc = await GetDocumentAsync();

        var operation = doc.RootElement.GetProperty("paths").GetProperty("/api/v1/notifications/send").GetProperty("post");
        Assert.Equal([M10], operation.GetProperty("tags").EnumerateArray().Select(t => t.GetString()!).ToArray());
    }

    /// <summary>
    /// Every operation has an <c>operationId</c> of the form <c>Controller_Action</c>, a stub controller's
    /// <c>Stubs</c> suffix is dropped, and no two operations share an id.
    /// </summary>
    [Fact]
    public async Task Every_operation_has_a_unique_operation_id()
    {
        using var doc = await GetDocumentAsync();

        var ids = new List<string?>();
        foreach (var path in doc.RootElement.GetProperty("paths").EnumerateObject())
        {
            foreach (var operation in path.Value.EnumerateObject().Where(o => o.Value.ValueKind == JsonValueKind.Object))
            {
                ids.Add(operation.Value.TryGetProperty("operationId", out var id) ? id.GetString() : null);
            }
        }

        Assert.NotEmpty(ids);
        Assert.DoesNotContain(null, ids);
        Assert.Empty(ids.GroupBy(id => id).Where(g => g.Count() > 1).Select(g => g.Key));
        Assert.DoesNotContain(ids, id => id!.Contains("Stubs_", StringComparison.Ordinal));
        Assert.Contains("MyPoints_GetPoints", ids);
        Assert.Contains("Notifications_GetInbox", ids);
    }

    private async Task<JsonDocument> GetDocumentAsync()
    {
        await using var api = await ApiHost.StartAsync(_connectionString, [("Swagger__Enabled", "true")]);
        return JsonDocument.Parse(await api.Client.GetStringAsync("/openapi/v1.json"));
    }

    private static void CollectMixedNumberTypes(JsonElement element, string path, List<string> found)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (element.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.Array)
            {
                var types = type.EnumerateArray().Select(t => t.GetString()).ToHashSet();
                if (types.Contains("string") && (types.Contains("integer") || types.Contains("number")))
                {
                    found.Add(path);
                }
            }

            foreach (var property in element.EnumerateObject())
            {
                CollectMixedNumberTypes(property.Value, $"{path}/{property.Name}", found);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var item in element.EnumerateArray())
            {
                CollectMixedNumberTypes(item, $"{path}/{index++}", found);
            }
        }
    }
}
