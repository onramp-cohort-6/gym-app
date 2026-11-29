using MediatR;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Policy;

namespace Core.Application.Common.Behaviors;

/// <summary>
/// S9 sign-in gate. While the policy says email verification is required and the caller has an
/// unverified email, every request is refused with 403 <c>Auth.EmailVerificationRequired</c>
/// except the ones marked <see cref="IAllowDuringEmailVerification"/> (and the two forced-change
/// allow-lists, which have their own gates and priority).
/// <para>
/// Never locks anybody out: it stands down when the policy's <c>RequireEmailVerification</c> is off
/// (flag off, email service inactive, or the service suspended because it is failing), for a
/// caller with no email (username-only), for platform admins (the override authority — if they
/// were gated nobody could repair a broken email setup) and inside support sessions. Read from the
/// live <c>CallerContext</c>, never a token hint. A reader of the
/// anonymous pipeline (login, register, public verify) is untouched: no signed-in user, no gate.
/// </para>
/// </summary>
public sealed class EmailVerificationEnforcementBehavior<TRequest, TResponse>(
    ICallerContextService callerContextService,
    ICurrentUserService currentUserService,
    IOrganisationPolicy policy)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IBaseRequest
    where TResponse : Result
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (request is IAllowDuringEmailVerification or IAllowDuringCredentialsChange or IAllowDuringPasswordChange
            || currentUserService.UserId is null)
        {
            return await next();
        }

        var snapshot = await policy.GetSnapshotAsync(cancellationToken);
        if (!snapshot.ForceEmailVerificationAtSignIn)
        {
            return await next();
        }

        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (callerResult.IsSuccess)
        {
            var caller = callerResult.Value!;
            if (EmailVerificationRule.IsRequired(snapshot, caller))
            {
                return CreateFailureResponse(Error.Forbidden(
                    "Auth.EmailVerificationRequired",
                    "Verify your email address to continue."));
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
