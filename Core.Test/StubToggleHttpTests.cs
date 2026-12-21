using System.Net;
using System.Text.Json;
using Core.Api.Common.Responses;
using Core.Api.Stubs;
using Core.Application.Common.Paging;
using Core.Test;
using Core.Test.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

[assembly: HostingStartup(typeof(TestStubHostingStartup))]

namespace Core.Test;

/// <summary>
/// S0.2 (#64) acceptance through the REAL <c>Core.Api</c> pipeline (see <see cref="ApiHost"/>): a <c>[Stub]</c> action
/// answers 501 <c>Stub.Disabled</c> while <c>Stubs:Enabled</c> is off and runs (200, status true) while it is on.
/// The stub used is test-only: an <see cref="IHostingStartup"/> adds this assembly's <see cref="TestStubController"/>
/// only when the test asks for it through <c>ASPNETCORE_HOSTINGSTARTUPASSEMBLIES</c>.
/// </summary>
[Collection("Integration")]
public sealed class StubToggleHttpTests(PgContainerFixture fixture) : IntegrationTestBase(fixture)
{
    private const string Route = "/api/v1/test-stub";

    private readonly string _connectionString = fixture.ConnectionString;

    /// <summary>With <c>Stubs:Enabled</c> false the stub does not run: 501 and the disabled envelope with null payload.</summary>
    [Fact]
    public async Task A_stub_answers_501_while_stubs_are_disabled()
    {
        await using var api = await StartAsync(enabled: false);

        var response = await api.Client.GetAsync(Route);

        Assert.Equal(HttpStatusCode.NotImplemented, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        Assert.False(root.GetProperty("status").GetBoolean());
        Assert.Equal("Stub.Disabled", root.GetProperty("code").GetString());
        Assert.Equal("This endpoint is not built yet.", root.GetProperty("message").GetString());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("errors").ValueKind);
        Assert.Equal(JsonValueKind.Null, root.GetProperty("payload").ValueKind);
    }

    /// <summary>With <c>Stubs:Enabled</c> true the stub runs: 200 and the success envelope with its sample payload.</summary>
    [Fact]
    public async Task A_stub_returns_its_sample_while_stubs_are_enabled()
    {
        await using var api = await StartAsync(enabled: true);

        var response = await api.Client.GetAsync(Route);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        Assert.True(root.GetProperty("status").GetBoolean());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("code").ValueKind);
        var payload = root.GetProperty("payload");
        Assert.Equal("sample", payload.GetProperty("value").GetString());
        Assert.Equal("17122026", payload.GetProperty("day").GetString());
        Assert.Equal("07:30", payload.GetProperty("at").GetString());
    }

    /// <summary>The OpenAPI document marks the stub with <c>x-stub: true</c> and lists its <c>[StubErrors]</c> codes in <c>x-error-codes</c>.</summary>
    [Fact]
    public async Task The_openapi_document_marks_stubs_and_their_error_codes()
    {
        await using var api = await StartAsync(enabled: false, ("Swagger__Enabled", "true"));

        var response = await api.Client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var operation = doc.RootElement.GetProperty("paths").GetProperty(Route).GetProperty("get");
        Assert.True(operation.GetProperty("x-stub").GetBoolean());
        Assert.Equal(["Test.First", "Test.Second"], operation.GetProperty("x-error-codes").EnumerateArray().Select(e => e.GetString()!).ToArray());
    }

    /// <summary>
    /// DateOnly and TimeOnly are strings with the ddMMyyyy and HH:mm patterns (no format), and the generated
    /// <c>CursorPage&lt;T&gt;</c> schema does not replace the hand-made <c>CursorPage</c> component.
    /// </summary>
    [Fact]
    public async Task The_openapi_document_describes_gym_local_values_and_keeps_the_cursor_page_component()
    {
        await using var api = await StartAsync(enabled: false, ("Swagger__Enabled", "true"));

        using var doc = JsonDocument.Parse(await api.Client.GetStringAsync("/openapi/v1.json"));
        var schemas = doc.RootElement.GetProperty("components").GetProperty("schemas");
        var properties = schemas.GetProperty(nameof(TestStubPayload)).GetProperty("properties");

        var day = properties.GetProperty("day");
        Assert.Equal("string", day.GetProperty("type").GetString());
        Assert.Equal(@"^\d{8}$", day.GetProperty("pattern").GetString());
        Assert.False(day.TryGetProperty("format", out _));
        var at = properties.GetProperty("at");
        Assert.Equal("^([01]\\d|2[0-3]):[0-5]\\d$", at.GetProperty("pattern").GetString());
        Assert.False(at.TryGetProperty("format", out _));

        Assert.Equal("opaque; null on the last page",
            schemas.GetProperty("CursorPage").GetProperty("properties").GetProperty("nextCursor").GetProperty("description").GetString());
        Assert.Contains(schemas.EnumerateObject(), s => s.Name.StartsWith("CursorPageOf", StringComparison.Ordinal));
    }

    /// <summary>Query-string DateOnly (ddMMyyyy) and TimeOnly (HH:mm) bind like body fields; another date format is refused.</summary>
    [Fact]
    public async Task Query_string_dates_and_times_use_the_gym_local_formats()
    {
        await using var api = await StartAsync(enabled: true);

        var ok = await api.Client.GetAsync(Route + "/echo?day=05012027&at=18:45");
        var wrongFormat = await api.Client.GetAsync(Route + "/echo?day=2027-01-05");

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        using var doc = JsonDocument.Parse(await ok.Content.ReadAsStringAsync());
        var payload = doc.RootElement.GetProperty("payload");
        Assert.Equal("05012027", payload.GetProperty("day").GetString());
        Assert.Equal("18:45", payload.GetProperty("at").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, wrongFormat.StatusCode);
    }

    private Task<ApiHost> StartAsync(bool enabled, params (string Name, string Value)[] extra) =>
        ApiHost.StartAsync(
            _connectionString,
            [("Stubs__Enabled", enabled ? "true" : "false"), ("ASPNETCORE_HOSTINGSTARTUPASSEMBLIES", "Core.Test"), .. extra]);
}

/// <summary>Sample payload of the test stub.</summary>
public sealed record TestStubPayload(string Value, DateOnly Day, TimeOnly At);

/// <summary>A minimal stub, only present in hosts started by this test class.</summary>
[ApiController]
[Route("api/v1/test-stub")]
[AllowAnonymous]
public sealed class TestStubController : ControllerBase
{
    /// <summary>Returns a fixed sample.</summary>
    [HttpGet]
    [Stub]
    [StubErrors("Test.First", "Test.Second")]
    [ProducesResponseType<BaseResponse<TestStubPayload>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<TestStubPayload>> Get() => this.StubOk(Sample);

    /// <summary>Returns the sample as a one-item cursor page.</summary>
    [HttpGet("page")]
    [Stub]
    [ProducesResponseType<BaseResponse<CursorPage<TestStubPayload>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<TestStubPayload>>> Page() => this.StubOk(new CursorPage<TestStubPayload>([Sample], null));

    /// <summary>Echoes query-string gym-local values, to check their binding.</summary>
    [HttpGet("echo")]
    [Stub]
    [ProducesResponseType<BaseResponse<TestStubPayload>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<TestStubPayload>> Echo([FromQuery] DateOnly day, [FromQuery] TimeOnly? at) =>
        this.StubOk(new TestStubPayload("echo", day, at ?? TimeOnly.MinValue));

    private static readonly TestStubPayload Sample = new("sample", new DateOnly(2026, 12, 17), new TimeOnly(7, 30));
}

/// <summary>Adds this assembly as an MVC application part so <see cref="TestStubController"/> is routed.</summary>
public sealed class TestStubHostingStartup : IHostingStartup
{
    public void Configure(IWebHostBuilder builder) =>
        builder.ConfigureServices(services => services.AddMvcCore().AddApplicationPart(typeof(TestStubController).Assembly));
}
