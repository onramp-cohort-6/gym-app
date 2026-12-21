using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Core.Api.OpenApi;

/// <summary>
/// Keeps <c>null</c> out of an enum's list of values. When an enum is only ever used as a nullable property,
/// ASP.NET puts <c>null</c> into the shared enum schema itself, although each property already says
/// <c>oneOf: [null, enum]</c>. Client generators then build the enum as a wrapper that cannot read <c>null</c> (the
/// Dart client, S0.3, failed on every such field). Nullability stays where it belongs, on the property. Only the
/// document changes; the wire format does not.
/// </summary>
internal sealed class EnumNullSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
        if (type.IsEnum && schema.Enum is { Count: > 0 } values && values.Any(value => value is null))
        {
            schema.Enum = values.Where(value => value is not null).ToList();
        }

        return Task.CompletedTask;
    }
}
