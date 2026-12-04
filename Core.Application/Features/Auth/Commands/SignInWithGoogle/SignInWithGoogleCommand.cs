using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;
using Core.Application.Features.Auth.Queries.Login;

namespace Core.Application.Features.Auth.Commands.SignInWithGoogle;

/// <summary>
/// Signs in (or signs up) with a Google ID token obtained in the browser through Google Identity Services.
/// Public, rate-limited, and gated by the <see cref="Capability.GoogleSignIn"/> capability (403
/// <c>Feature.Disabled</c> while no client id is configured). The answer is exactly what <c>POST /auth/login</c>
/// answers: a token pair, or an MFA challenge when the account has MFA (Google sign-in never skips it).
/// <c>Nonce</c> is the random value the browser gave Google Identity Services; it must equal the token's <c>nonce</c> claim.
/// </summary>
[RequiresCapability(Capability.GoogleSignIn)]
public sealed record SignInWithGoogleCommand(string IdToken, string Nonce) : ICommand<AuthTokenResponse>;
