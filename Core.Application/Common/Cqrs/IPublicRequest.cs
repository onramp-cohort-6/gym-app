namespace Core.Application.Common.Cqrs;

/// <summary>
/// A request that reads public data and never looks at the caller. It passes the sign-in gates (email verification and
/// forced credentials or password change), so a signed-in person is served exactly like a visitor without an account.
/// Never put it on a request that reads or changes anything of the caller.
/// </summary>
public interface IPublicRequest : IAllowDuringEmailVerification, IAllowDuringCredentialsChange;
