namespace Core.Application.Common.Cqrs;

/// <summary>
/// Marker for requests that stay reachable while the caller must choose a new password
/// (the "password only" forced-change level): the password change itself, refresh, logout.
/// Enforced by <see cref="Core.Application.Common.Behaviors.PasswordChangeEnforcementBehavior{TRequest,TResponse}"/>.
/// </summary>
public interface IAllowDuringPasswordChange
{
}
