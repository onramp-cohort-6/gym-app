using MediatR;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Policy;

namespace Core.Application.Common.Behaviors;

/// <summary>
/// Blocks commands marked <see cref="IRequireVerifiedEmail"/> unless the caller's email is
/// verified. Checked against <c>CallerContext</c> (reloaded from the DB per request) rather
/// than a JWT claim, since a user can verify mid-session and the access token wouldn't reflect
/// that until its next refresh.
///
/// Stands down entirely when the policy says verification isn't required — the stored
/// <c>RequireEmailVerification</c> flag is off, or the email service isn't active (nobody could
/// ever receive the code). Reads through <see cref="IOrganisationPolicy"/>, never AppSettings.
/// </summary>
public sealed class EmailVerificationBehavior<TRequest, TResponse>(
    ICallerContextService callerContextService,
    IOrganisationPolicy policy)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequireVerifiedEmail
    where TResponse : Result
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var snapshot = await policy.GetSnapshotAsync(cancellationToken);
        if (!snapshot.RequireEmailVerification)
        {
            return await next();
        }

        var callerResult = await callerContextService.GetAsync(cancellationToken);
        // A user with no email (username-only) has nothing to verify and must not be locked out.
        if (callerResult.IsSuccess && callerResult.Value!.HasEmail && !callerResult.Value.EmailVerified)
        {
            return CreateFailureResponse(Error.Forbidden(
                "Auth.EmailNotVerified",
                "Please verify your email address before performing this action."));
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
