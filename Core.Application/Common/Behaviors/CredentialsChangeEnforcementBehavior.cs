using MediatR;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Interfaces;

namespace Core.Application.Common.Behaviors;

/// <summary>
/// Blocks every request while the caller's <c>User.MustChangeCredentials</c> flag is set,
/// except requests marked <see cref="IAllowDuringCredentialsChange"/> — the force-change
/// screen needs exactly those (rotate credentials, refresh, log out) to get unblocked.
///
/// Checked against <c>CallerContext</c> (reloaded from the DB per request) rather than a
/// JWT claim, so the moment the password is rotated the very next request succeeds — the
/// client never has to wait for token expiry.
/// </summary>
public sealed class CredentialsChangeEnforcementBehavior<TRequest, TResponse>(
    ICallerContextService callerContextService,
    ICurrentUserService currentUserService)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IBaseRequest
    where TResponse : Result
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (request is IAllowDuringCredentialsChange || currentUserService.UserId is null)
        {
            return await next();
        }

        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (callerResult.IsSuccess && callerResult.Value!.MustChangeCredentials)
        {
            return CreateFailureResponse(Error.Forbidden(
                "Auth.CredentialsChangeRequired",
                "You must change your credentials before continuing."));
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
