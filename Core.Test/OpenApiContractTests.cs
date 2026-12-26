using System.Text.Json;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// The OpenAPI document is ready for client generation (Dart S0.3, TypeScript S0.4): version 3.1, numbers
/// described as numbers, typed responses on the notification inbox, gym and media routes, notifications in M10,
/// a unique, stable <c>operationId</c> on every operation, and body timestamps as <c>ddMMyyyy HH:mm:ss</c> strings.
/// Read through the real <c>Core.Api</c> host.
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
    /// The document has no <c>servers</c> list, so the host that exported it never reaches generated clients.
    /// </summary>
    [Fact]
    public async Task The_document_has_no_servers()
    {
        using var doc = await GetDocumentAsync();

        Assert.False(doc.RootElement.TryGetProperty("servers", out _));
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
    [InlineData("/api/v1/Gyms/join", "post", "BaseResponseOfJoinGymResult", "M1 Identity and gyms")]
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

    /// <summary>
    /// The starter routes the member app uses for its gym switcher and account settings declare their envelope as
    /// the 200 response, so the generated client gets typed results.
    /// </summary>
    [Theory]
    [InlineData("/api/v1/account/profile", "get", "BaseResponseOfGetMyProfileResponse")]
    [InlineData("/api/v1/users/me/change-password", "post", "BaseResponse")]
    [InlineData("/api/v1/account/sessions", "get", "BaseResponseOfIReadOnlyListOfSessionResponse")]
    [InlineData("/api/v1/account/sessions/{sessionId}", "delete", "BaseResponse")]
    [InlineData("/api/v1/Auth/my-workspaces", "get", "BaseResponseOfIReadOnlyListOfWorkspaceMembershipResponse")]
    public async Task Account_routes_the_app_uses_declare_their_envelope(string path, string method, string schema)
    {
        using var doc = await GetDocumentAsync();

        var operation = doc.RootElement.GetProperty("paths").GetProperty(path).GetProperty(method);
        var reference = operation.GetProperty("responses").GetProperty("200").GetProperty("content")
            .GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString();
        Assert.Equal($"#/components/schemas/{schema}", reference);
    }

    /// <summary>
    /// <c>POST /auth/switch-workspace</c> stays without a declared body: a native client gets the refresh token in the
    /// body and a web client gets a cookie instead, so one type would mislead one of them. The sign-in item decides.
    /// </summary>
    [Fact]
    public async Task Switch_workspace_declares_no_body()
    {
        using var doc = await GetDocumentAsync();

        var response = doc.RootElement.GetProperty("paths").GetProperty("/api/v1/Auth/switch-workspace")
            .GetProperty("post").GetProperty("responses").GetProperty("200");
        Assert.False(response.TryGetProperty("content", out _));
    }

    /// <summary>
    /// No enum schema lists <c>null</c> among its values; a nullable enum property keeps <c>null</c> on the property
    /// itself (<c>oneOf</c> with a <c>null</c> type), as <c>PartnerSearchRowDto.experienceLevel</c> shows.
    /// </summary>
    [Fact]
    public async Task Enum_schemas_never_list_null_and_nullable_properties_keep_it()
    {
        using var doc = await GetDocumentAsync();
        var schemas = doc.RootElement.GetProperty("components").GetProperty("schemas");

        var withNull = schemas.EnumerateObject()
            .Where(s => s.Value.TryGetProperty("enum", out var values)
                && values.EnumerateArray().Any(v => v.ValueKind == JsonValueKind.Null))
            .Select(s => s.Name)
            .ToList();
        Assert.Empty(withNull);

        var experience = schemas.GetProperty("ExperienceLevel").GetProperty("enum").EnumerateArray()
            .Select(v => v.GetString()).ToArray();
        Assert.Equal(["Beginner", "Intermediate", "Advanced"], experience);

        var property = schemas.GetProperty("PartnerSearchRowDto").GetProperty("properties").GetProperty("experienceLevel");
        var oneOf = property.GetProperty("oneOf").EnumerateArray().Select(o => o.GetRawText()).ToArray();
        Assert.Contains(oneOf, o => o.Contains("\"null\""));
        Assert.Contains(oneOf, o => o.Contains("#/components/schemas/ExperienceLevel"));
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

    /// <summary>
    /// No schema in the document claims <c>format: date-time</c> except a query-string timestamp, which the default
    /// MVC binder reads as ISO 8601. Bodies carry <c>ddMMyyyy HH:mm:ss</c>, so a generator must not parse them as ISO 8601.
    /// </summary>
    [Fact]
    public async Task Only_query_string_timestamps_keep_format_date_time()
    {
        using var doc = await GetDocumentAsync();

        var found = new List<string>();
        CollectDateTimeFormats(doc.RootElement, "#", found);

        Assert.NotEmpty(found);
        Assert.All(found, path => Assert.Matches(@"/parameters/\d+/schema$", path));
        var from = doc.RootElement.GetProperty("paths").GetProperty("/api/v1/Activity").GetProperty("get")
            .GetProperty("parameters").EnumerateArray().Single(p => p.GetProperty("name").GetString() == "from");
        Assert.Equal("query", from.GetProperty("in").GetString());
        Assert.Equal("date-time", from.GetProperty("schema").GetProperty("format").GetString());
    }

    /// <summary>
    /// A body timestamp is a string with the <c>ddMMyyyy HH:mm:ss</c> pattern and no format; a nullable one keeps <c>null</c>.
    /// </summary>
    [Fact]
    public async Task Body_timestamps_are_ddMMyyyy_HHmmss_strings()
    {
        using var doc = await GetDocumentAsync();
        var schemas = doc.RootElement.GetProperty("components").GetProperty("schemas");

        var occurredAt = schemas.GetProperty("PointTransactionDto").GetProperty("properties").GetProperty("occurredAt");
        Assert.Equal("string", occurredAt.GetProperty("type").GetString());
        Assert.Equal(TimestampPattern, occurredAt.GetProperty("pattern").GetString());
        Assert.False(occurredAt.TryGetProperty("format", out _));

        var endedAt = schemas.GetProperty("PartnershipDto").GetProperty("properties").GetProperty("endedAt");
        Assert.Equal(["null", "string"], endedAt.GetProperty("type").EnumerateArray().Select(t => t.GetString()!).Order().ToArray());
        Assert.Equal(TimestampPattern, endedAt.GetProperty("pattern").GetString());
        Assert.False(endedAt.TryGetProperty("format", out _));
    }

    private const string TimestampPattern = @"^\d{8} \d{2}:\d{2}:\d{2}$";

    private static void CollectDateTimeFormats(JsonElement element, string path, List<string> found)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (element.TryGetProperty("format", out var format) && format.ValueKind == JsonValueKind.String
                && format.GetString() == "date-time")
            {
                found.Add(path);
            }

            foreach (var property in element.EnumerateObject())
            {
                CollectDateTimeFormats(property.Value, $"{path}/{property.Name}", found);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var item in element.EnumerateArray())
            {
                CollectDateTimeFormats(item, $"{path}/{index++}", found);
            }
        }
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
