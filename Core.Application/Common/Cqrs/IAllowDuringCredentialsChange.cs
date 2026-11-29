namespace Core.Application.Common.Cqrs;

/// <summary>
/// Marker for requests that must stay reachable while the caller's
/// <c>User.MustChangeCredentials</c> flag is set — enforced by
/// <see cref="Core.Application.Common.Behaviors.CredentialsChangeEnforcementBehavior{TRequest,TResponse}"/>.
/// Only the requests the force-change screen itself needs (rotating the credentials,
/// refreshing/logging out the session) carry this — everything else is blocked.
/// </summary>
public interface IAllowDuringCredentialsChange
{
}
