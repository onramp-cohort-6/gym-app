using Core.Application.Common.Cqrs;

namespace Core.Application.Features.ExternalLogins.Commands.UnlinkExternalLogin;

/// <summary>
/// Removes the caller's link to an external provider. Refused (409 <c>ExternalLogin.LastSignInMethod</c>) when it
/// would leave the account with no way to sign in: no password set and no other linked provider. Deliberately
/// not behind the capability: switching Google sign-in off must never stop anyone from disconnecting it.
/// </summary>
public sealed record UnlinkExternalLoginCommand(string Provider) : ICommand, IForbiddenInSupportSession;
