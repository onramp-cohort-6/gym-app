using System.Reflection;
using MediatR;
using Core.Application.Common.Policy;

namespace Core.Application.Common.Behaviors;

/// <summary>
/// Refuses a request with 403 <c>Feature.Disabled</c> while the capability it needs is off —
/// declared by <see cref="RequiresCapabilityAttribute"/> on the request class, or computed per
/// request via <see cref="ICapabilityRequest"/> (channel-specific features). Runs right after
/// validation and before every other gate, so a disabled feature is refused before anything
/// else touches it. Requests that declare nothing pass straight through.
/// </summary>
public sealed class CapabilityBehavior<TRequest, TResponse>(IOrganisationPolicy policy)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IBaseRequest
    where TResponse : Result
{
    private static readonly Capability? StaticCapability =
        typeof(TRequest).GetCustomAttribute<RequiresCapabilityAttribute>()?.Capability;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var dynamicCapability = (request as ICapabilityRequest)?.GetRequiredCapability();
        if (StaticCapability is null && dynamicCapability is null)
        {
            return await next();
        }

        foreach (var capability in new[] { StaticCapability, dynamicCapability }.OfType<Capability>())
        {
            if (!await policy.IsEnabledAsync(capability, cancellationToken))
            {
                return CreateFailureResponse(Error.Forbidden(
                    "Feature.Disabled",
                    "This feature is not available because the service it depends on is not active."));
            }
        }

        return await next();
    }

    private static TResponse CreateFailureResponse(Error error)
    {
        if (typeof(TResponse) == typeof(Result))
        {
            return (TResponse)(object)Result.Failure(error);
        }

        if (typeof(TResponse).IsGenericType && typeof(TResponse).GetGenericTypeDefinition() == typeof(Result<>))
        {
            var failureMethod = typeof(TResponse).GetMethod(
                nameof(Result<int>.Failure),
                new[] { typeof(Error) });

            if (failureMethod is not null)
            {
                return (TResponse)failureMethod.Invoke(null, new object[] { error })!;
            }
        }

        throw new InvalidOperationException($"Unsupported Result type: {typeof(TResponse).FullName}");
    }
}
