namespace Core.Application.Common.Cqrs;

/// <summary>
/// Marker for commands that must be blocked until the caller has verified their email —
/// enforced by <see cref="Core.Application.Common.Behaviors.EmailVerificationBehavior{TRequest,TResponse}"/>.
/// </summary>
public interface IRequireVerifiedEmail
{
}
