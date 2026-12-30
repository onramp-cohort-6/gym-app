using System.Text.Json.Nodes;
using Core.Api.Stubs;
using Core.Application.Common.Features;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Core.Api.OpenApi;

/// <summary>
/// Shapes the generated OpenAPI document into the gym API contract (P.6A, docs/gym/api-contract.md):
/// declares the twelve module tags (M1 to M11 plus Platform) in a fixed order, each with its feature
/// key(s) (<c>x-feature-key</c>) and an example error code (<c>x-error-code-example</c>); adds the
/// shared <c>ApiEnvelope</c>, <c>CursorPage</c> and <c>OffsetPage</c> component schemas; gives every
/// operation exactly one module tag (the controller's <see cref="GymModuleAttribute"/>, else its controller
/// name, else Platform) and a stable <c>operationId</c> (<c>Controller_Action</c>, see <see cref="OperationId"/>); and marks stubs (S0.1) with <c>x-stub: true</c> and their <see cref="StubErrorsAttribute"/>
/// codes as <c>x-error-codes</c>. Paths, parameters, responses and security are left as generated.
/// Registered via <c>AddOpenApi</c> in Program.cs.
/// </summary>
internal sealed class GymContractTransformer : IOpenApiDocumentTransformer, IOpenApiOperationTransformer
{
    private const string M1 = "M1 Identity and gyms";
    private const string M2 = "M2 Memberships and accounting";
    private const string M3 = "M3 Services and booking";
    private const string M4 = "M4 Check-in, points, badges, leaderboards";
    private const string M5 = "M5 Challenges";
    private const string M6 = "M6 Gym shop";
    private const string M7 = "M7 Social feed";
    private const string M8 = "M8 Chat and train together";
    private const string M9 = "M9 Reports and moderation";
    private const string M10 = "M10 Notifications and Comeback";
    private const string M11 = "M11 AI";
    private const string Platform = "Platform";

    private sealed record ModuleTag(string Name, string Description, string[] FeatureKeys, string ErrorCodeExample);

    /// <summary>The module tags, in document order. Feature keys come from <see cref="FeatureRegistry.Keys"/> only.</summary>
    private static readonly ModuleTag[] ModuleTags =
    [
        new(M1, "Accounts, gyms and joining a gym.", [], "Gym.InvalidJoinCode"),
        new(M2, "Membership plans, subscriptions and gym accounting.", [FeatureRegistry.Keys.GymMemberships, FeatureRegistry.Keys.GymAccounting], "Subscription.NotActive"),
        new(M3, "Gym services, schedules and booking.", [FeatureRegistry.Keys.GymServices], "Booking.SlotFull"),
        new(M4, "Check-in, points, badges and leaderboards.", [FeatureRegistry.Keys.GymCheckIn], "CheckIn.TooFar"),
        new(M5, "Gym challenges and participation.", [FeatureRegistry.Keys.GymChallenges], "Challenge.NotActive"),
        new(M6, "The gym shop: products, stock and orders.", [FeatureRegistry.Keys.GymShop], "Shop.OutOfStock"),
        new(M7, "Posts, comments, reactions and media.", [FeatureRegistry.Keys.GymSocial], "Comment.ReplyTooDeep"),
        new(M8, "Member chat and train-together partners.", [FeatureRegistry.Keys.GymChat, FeatureRegistry.Keys.GymTrainTogether], "Message.NotPartners"),
        new(M9, "Content reports and moderation.", [FeatureRegistry.Keys.GymReports], "Report.AlreadyOpen"),
        new(M10, "Gym notifications and Comeback nudges.", [FeatureRegistry.Keys.NotificationsInbox, FeatureRegistry.Keys.GymComeback], "Notification.NotFound"),
        new(M11, "AI assistant, buddy matching and coach.", [FeatureRegistry.Keys.GymAiAssistant, FeatureRegistry.Keys.GymAiBuddyMatching, FeatureRegistry.Keys.GymAiCoach], "Knowledge.DocumentNotFound"),
        new(Platform, "Starter platform features: auth, account, workspaces, admin.", [], "Auth.InvalidCredentials"),
    ];

    /// <summary><see cref="GymModuleAttribute"/> value to tag name.</summary>
    private static readonly Dictionary<GymModuleTag, string> AttributeModules = new()
    {
        [GymModuleTag.M1] = M1,
        [GymModuleTag.M2] = M2,
        [GymModuleTag.M3] = M3,
        [GymModuleTag.M4] = M4,
        [GymModuleTag.M5] = M5,
        [GymModuleTag.M6] = M6,
        [GymModuleTag.M7] = M7,
        [GymModuleTag.M8] = M8,
        [GymModuleTag.M9] = M9,
        [GymModuleTag.M10] = M10,
        [GymModuleTag.M11] = M11,
        [GymModuleTag.Platform] = Platform,
    };

    /// <summary>
    /// Controller name (without the "Controller" suffix) to module tag, for controllers written before
    /// <see cref="GymModuleAttribute"/>. New gym controllers carry the attribute instead.
    /// </summary>
    private static readonly Dictionary<string, string> ControllerModules = new(StringComparer.Ordinal)
    {
        ["Gyms"] = M1,
        ["Media"] = M7,
        ["Notifications"] = M10,
        ["NotificationsAdmin"] = M10,
    };

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        // Replaces the generated per-controller tags; every operation now carries one of these.
        document.Tags = new HashSet<OpenApiTag>(ModuleTags.Select(ToOpenApiTag));

        document.Components ??= new OpenApiComponents();
        document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();
        document.Components.Schemas.TryAdd("ApiEnvelope", ApiEnvelopeSchema());
        document.Components.Schemas.TryAdd("CursorPage", CursorPageSchema());
        document.Components.Schemas.TryAdd("OffsetPage", OffsetPageSchema());

        return Task.CompletedTask;
    }

    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var action = context.Description.ActionDescriptor;
        var controller = (action as ControllerActionDescriptor)?.ControllerName;
        var attribute = action.EndpointMetadata.OfType<GymModuleAttribute>().FirstOrDefault();
        var module = attribute is not null ? AttributeModules[attribute.Module]
            : controller is not null && ControllerModules.TryGetValue(controller, out var mapped) ? mapped
            : Platform;

        operation.Tags = new HashSet<OpenApiTagReference> { new(module, context.Document) };
        operation.OperationId ??= OperationId(action as ControllerActionDescriptor);

        if (action.EndpointMetadata.OfType<StubAttribute>().Any())
        {
            operation.Extensions ??= new Dictionary<string, IOpenApiExtension>();
            operation.Extensions["x-stub"] = new JsonNodeExtension(JsonValue.Create(true));
        }

        var errors = action.EndpointMetadata.OfType<StubErrorsAttribute>().FirstOrDefault();
        if (errors is { Codes.Count: > 0 })
        {
            operation.Extensions ??= new Dictionary<string, IOpenApiExtension>();
            operation.Extensions["x-error-codes"] =
                new JsonNodeExtension(new JsonArray(errors.Codes.Select(c => (JsonNode?)JsonValue.Create(c)).ToArray()));
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// <c>{Controller}_{Action}</c>, with a trailing <c>Stubs</c> dropped from the controller name, e.g.
    /// <c>MyPoints_GetPoints</c>. Client generators name their methods after it, so a real controller that
    /// replaces a stub keeps the stub's controller name (without <c>Stubs</c>) and its action names.
    /// An explicit <c>[EndpointName]</c> is kept as it is.
    /// </summary>
    private static string? OperationId(ControllerActionDescriptor? action)
    {
        if (action is null)
        {
            return null;
        }

        const string StubSuffix = "Stubs";
        var controller = action.ControllerName.EndsWith(StubSuffix, StringComparison.Ordinal)
            ? action.ControllerName[..^StubSuffix.Length]
            : action.ControllerName;
        return $"{controller}_{action.ActionName}";
    }

    private static OpenApiTag ToOpenApiTag(ModuleTag tag)
    {
        var extensions = new Dictionary<string, IOpenApiExtension>();
        if (tag.FeatureKeys.Length > 0)
        {
            extensions["x-feature-key"] = StringExtension(string.Join(", ", tag.FeatureKeys));
        }

        extensions["x-error-code-example"] = StringExtension(tag.ErrorCodeExample);

        return new OpenApiTag { Name = tag.Name, Description = tag.Description, Extensions = extensions };
    }

    private static JsonNodeExtension StringExtension(string value) => new(JsonValue.Create(value));

    /// <summary>Mirrors <c>BaseResponse</c> / <c>BaseResponse&lt;T&gt;</c> (Core.Api/Common/Responses).</summary>
    private static OpenApiSchema ApiEnvelopeSchema() => new()
    {
        Type = JsonSchemaType.Object,
        Required = new HashSet<string> { "status" },
        Properties = new Dictionary<string, IOpenApiSchema>
        {
            ["status"] = new OpenApiSchema { Type = JsonSchemaType.Boolean },
            ["message"] = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null },
            ["code"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String | JsonSchemaType.Null,
                Description = "Module.Reason error code, null on success",
            },
            ["errors"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object | JsonSchemaType.Null,
                AdditionalProperties = new OpenApiSchema
                {
                    Type = JsonSchemaType.Array,
                    Items = new OpenApiSchema { Type = JsonSchemaType.String },
                },
            },
            ["payload"] = new OpenApiSchema(),
        },
    };

    private static OpenApiSchema CursorPageSchema() => new()
    {
        Type = JsonSchemaType.Object,
        Properties = new Dictionary<string, IOpenApiSchema>
        {
            ["items"] = new OpenApiSchema { Type = JsonSchemaType.Array, Items = new OpenApiSchema() },
            ["nextCursor"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String | JsonSchemaType.Null,
                Description = "opaque; null on the last page",
            },
        },
    };

    /// <summary>Mirrors <c>PagedResponse&lt;T&gt;</c> (Core.Application/Common/Paging).</summary>
    private static OpenApiSchema OffsetPageSchema() => new()
    {
        Type = JsonSchemaType.Object,
        Properties = new Dictionary<string, IOpenApiSchema>
        {
            ["items"] = new OpenApiSchema { Type = JsonSchemaType.Array, Items = new OpenApiSchema() },
            ["page"] = new OpenApiSchema { Type = JsonSchemaType.Integer },
            ["pageSize"] = new OpenApiSchema { Type = JsonSchemaType.Integer },
            ["totalCount"] = new OpenApiSchema { Type = JsonSchemaType.Integer },
            ["totalPages"] = new OpenApiSchema { Type = JsonSchemaType.Integer },
        },
    };
}
