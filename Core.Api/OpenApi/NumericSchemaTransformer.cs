using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Core.Api.OpenApi;

/// <summary>
/// Describes a numeric value as a number only. The web JSON defaults read a number sent as a string too, so the
/// generated schema says <c>type: [integer, string]</c> with a digit pattern; client generators then type the field
/// as an untyped value. This transformer drops the <c>string</c> type and the pattern and keeps <c>null</c> and the
/// <c>format</c>. Only the document changes: the server still accepts a number sent as a string.
/// </summary>
internal sealed class NumericSchemaTransformer : IOpenApiSchemaTransformer
{
    private static readonly HashSet<Type> NumericTypes =
    [
        typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint),
        typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal),
    ];

    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
        if (NumericTypes.Contains(type)
            && schema.Type is { } current
            && current.HasFlag(JsonSchemaType.String)
            && (current.HasFlag(JsonSchemaType.Integer) || current.HasFlag(JsonSchemaType.Number)))
        {
            schema.Type = current & ~JsonSchemaType.String;
            schema.Pattern = null;
        }

        return Task.CompletedTask;
    }
}
