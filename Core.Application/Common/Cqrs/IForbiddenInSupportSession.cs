namespace Core.Application.Common.Cqrs;

/// <summary>
/// Marker for requests a support session must never perform (S6): account-security changes of the
/// real user (password, email, MFA, deactivation), starting another support session. Enforced in
/// ONE place, <see cref="Behaviors.SupportSessionRestrictionBehavior{TRequest,TResponse}"/>.
/// </summary>
public interface IForbiddenInSupportSession
{
}
