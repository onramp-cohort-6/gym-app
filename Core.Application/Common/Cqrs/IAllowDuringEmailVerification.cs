namespace Core.Application.Common.Cqrs;

/// <summary>
/// Marker for requests that stay reachable while the caller must verify their email (S9): the
/// verification itself, resend, "correct my email", refresh, logout and the two reads the
/// verification screen needs (profile, policy).
/// Enforced by <see cref="Core.Application.Common.Behaviors.EmailVerificationEnforcementBehavior{TRequest,TResponse}"/>.
/// </summary>
public interface IAllowDuringEmailVerification
{
}
