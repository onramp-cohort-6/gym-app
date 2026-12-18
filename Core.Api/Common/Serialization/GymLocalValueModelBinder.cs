using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Core.Api.Common.Serialization;

/// <summary>
/// Binds <see cref="DateOnly"/> (<c>ddMMyyyy</c>) and <see cref="TimeOnly"/> (<c>HH:mm</c>) from the query string and
/// the route with the same formats as the JSON converters, so <c>?from=17122026</c> works like a body field.
/// A malformed value is a model-state error, answered like any other unbindable value (400 from <c>[ApiController]</c>).
/// </summary>
public sealed class GymLocalValueModelBinder(Type type) : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var raw = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (raw == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, raw);
        var value = raw.FirstValue;
        if (string.IsNullOrEmpty(value))
        {
            return Task.CompletedTask;
        }

        if (type == typeof(DateOnly)
            && DateOnly.TryParseExact(value, DateOnlyFormatConverter.Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            bindingContext.Result = ModelBindingResult.Success(date);
        }
        else if (type == typeof(TimeOnly)
            && TimeOnly.TryParseExact(value, TimeOnlyFormatConverter.Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            bindingContext.Result = ModelBindingResult.Success(time);
        }
        else
        {
            var format = type == typeof(DateOnly) ? DateOnlyFormatConverter.Format : TimeOnlyFormatConverter.Format;
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, $"Expected the format {format}.");
        }

        return Task.CompletedTask;
    }
}

/// <summary>Picks <see cref="GymLocalValueModelBinder"/> for <see cref="DateOnly"/>, <see cref="TimeOnly"/> and their nullable forms.</summary>
public sealed class GymLocalValueModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var type = Nullable.GetUnderlyingType(context.Metadata.ModelType) ?? context.Metadata.ModelType;
        return type == typeof(DateOnly) || type == typeof(TimeOnly) ? new GymLocalValueModelBinder(type) : null;
    }
}
