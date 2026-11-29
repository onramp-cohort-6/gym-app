using MediatR;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Interfaces;

namespace Core.Application.Common.Behaviors;

/// <summary>
/// Refuses (403 <c>Auth.SupportSessionRestricted</c>) every <see cref="IForbiddenInSupportSession"/>
/// request while the caller is inside a support session. Read from the live caller context.
/// </summary>
public sealed class SupportSessionRestrictionBehavior<TRequest, TResponse>(
    ICurrentUserService currentUserService)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IForbiddenInSupportSession
    where TResponse : Result
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        // The claim only says "this token is a support-session token"; the caller context behind
        // it is re-checked per request, so a forged claim without a valid grant cannot reach a handler.
        if (!currentUserService.IsSupportSession)
        {
            return await next();
        }

        var error = Error.Forbidden(
            "Auth.SupportSessionRestricted", "This action is not available inside a support session.");

        if (typeof(TResponse) == typeof(Result))
            return (TResponse)(object)Result.Failure(error);

        var failure = typeof(TResponse).GetMethod(nameof(Result<int>.Failure), new[] { typeof(Error) });
        if (typeof(TResponse).IsGenericType && failure is not null)
            return (TResponse)failure.Invoke(null, new object[] { error })!;

        throw new InvalidOperationException($"Unsupported Result type: {typeof(TResponse).FullName}");
    }
}
