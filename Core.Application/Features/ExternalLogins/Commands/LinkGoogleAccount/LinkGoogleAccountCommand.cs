using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Policy;

namespace Core.Application.Features.ExternalLogins.Commands.LinkGoogleAccount;

/// <summary>
/// Links a Google account to the signed-in user, proven by a fresh Google ID token. The Google email must be
/// verified. When it equals the account's own email the token alone is enough (the same mailbox); for any other
/// Google account the caller must also confirm their password (<c>CurrentPassword</c>), so a stolen session
/// cannot add a permanent back door. <c>Nonce</c> is the browser's random value and must equal the token's <c>nonce</c> claim. A user who has no password (a Google-created account) can only link a
/// Google account whose email matches. Never available in a support session.
/// </summary>
[RequiresCapability(Capability.GoogleSignIn)]
[RequiresFeature(FeatureRegistry.Keys.SocialLogin)]
public sealed record LinkGoogleAccountCommand(string IdToken, string Nonce, string? CurrentPassword = null)
    : ICommand<ExternalLoginDto>, IForbiddenInSupportSession;
