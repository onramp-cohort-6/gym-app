using MediatR;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Interfaces;

namespace Core.Application.Common.Behaviors;

/// <summary>
/// Second forced-change level. While the caller must choose a new password (their own flag,
/// or the session organisation's "required since" date — see <c>PasswordChangeRule</c>) every
/// request is refused with 403 <c>Auth.PasswordChangeRequired</c> except the ones marked
/// <see cref="IAllowDuringPasswordChange"/>. Read from <c>CallerContext</c> (live DB state per
/// request), never from a token hint. Runs after the credentials gate, which has priority.
/// </summary>
public sealed class PasswordChangeEnforcementBehavior<TRequest, TResponse>(
    ICallerContextService callerContextService,
    ICurrentUserService currentUserService)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IBaseRequest
    where TResponse : Result
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (request is IAllowDuringPasswordChange or IAllowDuringCredentialsChange || currentUserService.UserId is null)
        {
            return await next();
        }

        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (callerResult.IsSuccess && callerResult.Value!.MustChangePassword)
        {
            return CreateFailureResponse(Error.Forbidden(
                "Auth.PasswordChangeRequired",
                "You must choose a new password before continuing."));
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
