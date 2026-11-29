using System.Reflection;
using MediatR;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;

namespace Core.Application.Common.Behaviors;

/// <summary>
/// Refuses a request with 403 <c>Feature.Disabled</c> while the registry feature named by
/// <see cref="RequiresFeatureAttribute"/> is off for the caller in the session organisation. Runs right
/// after <see cref="CapabilityBehavior{TRequest,TResponse}"/>. Requests that declare no feature, callers
/// that cannot be resolved (the handler answers those) and platform admins / support sessions pass through.
/// </summary>
public sealed class FeatureBehavior<TRequest, TResponse>(
    ICallerContextService callerContextService,
    IFeatureGate featureGate) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IBaseRequest
    where TResponse : Result
{
    private static readonly string? FeatureKey =
        typeof(TRequest).GetCustomAttribute<RequiresFeatureAttribute>()?.Key;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (FeatureKey is null)
        {
            return await next();
        }

        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
        {
            return await next();
        }

        var caller = callerResult.Value!;
        if (caller.IsPlatformAdmin || caller.IsSupportSession)
        {
            return await next();
        }

        if (!await featureGate.IsEnabledAsync(FeatureKey, caller.UserId, caller.WorkspaceId, cancellationToken))
        {
            return CreateFailureResponse(Error.Forbidden(
                "Feature.Disabled",
                "This feature is switched off for you or your organisation."));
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
