using Core.Api.Common.Serialization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Core.Api.OpenApi;

/// <summary>
/// Describes <see cref="DateOnly"/> and <see cref="TimeOnly"/> as they go over the wire
/// (<see cref="DateOnlyFormatConverter"/>, <see cref="TimeOnlyFormatConverter"/>): a string with a pattern,
/// instead of the generated <c>format: date</c> / <c>format: time</c>. Applies to bodies and parameters alike.
/// </summary>
internal sealed class GymLocalValueSchemaTransformer : IOpenApiSchemaTransformer
{
    private const string DatePattern = @"^\d{8}$";
    private const string TimePattern = "^([01]\\d|2[0-3]):[0-5]\\d$";

    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
        if (type == typeof(DateOnly))
        {
            Apply(schema, DatePattern, "Gym-local date, ddMMyyyy");
        }
        else if (type == typeof(TimeOnly))
        {
            Apply(schema, TimePattern, "Gym-local time of day, HH:mm");
        }

        return Task.CompletedTask;
    }

    private static void Apply(OpenApiSchema schema, string pattern, string description)
    {
        var nullable = schema.Type.HasValue && schema.Type.Value.HasFlag(JsonSchemaType.Null);
        schema.Type = nullable ? JsonSchemaType.String | JsonSchemaType.Null : JsonSchemaType.String;
        schema.Format = null;
        schema.Pattern = pattern;
        schema.Description ??= description;
    }
}
