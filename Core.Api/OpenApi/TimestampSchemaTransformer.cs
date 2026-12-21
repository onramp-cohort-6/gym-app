using Core.Api.Common.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Core.Api.OpenApi;

/// <summary>
/// Describes a <see cref="DateTimeOffset"/> in a JSON body as it goes over the wire
/// (<see cref="DateTimeOffsetFormatConverter"/>): a string <c>ddMMyyyy HH:mm:ss</c>, always UTC, instead of the
/// generated <c>format: date-time</c>, which tells client generators to parse ISO 8601 and gets every timestamp wrong.
/// Applies to request and response bodies. A query-string <see cref="DateTimeOffset"/> is left as
/// <c>format: date-time</c>: it is bound by the default MVC binder, which reads ISO 8601 and refuses the body format.
/// Kept apart from <see cref="GymLocalValueSchemaTransformer"/>, which describes gym-local wall-clock values.
/// </summary>
internal sealed class TimestampSchemaTransformer : IOpenApiSchemaTransformer
{
    private const string Pattern = @"^\d{8} \d{2}:\d{2}:\d{2}$";
    private const string Description = "UTC timestamp, ddMMyyyy HH:mm:ss";

    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
        if (type != typeof(DateTimeOffset) || context.ParameterDescription?.Source == BindingSource.Query)
        {
            return Task.CompletedTask;
        }

        var nullable = schema.Type.HasValue && schema.Type.Value.HasFlag(JsonSchemaType.Null);
        schema.Type = nullable ? JsonSchemaType.String | JsonSchemaType.Null : JsonSchemaType.String;
        schema.Format = null;
        schema.Pattern = Pattern;
        schema.Description ??= Description;

        return Task.CompletedTask;
    }
}
