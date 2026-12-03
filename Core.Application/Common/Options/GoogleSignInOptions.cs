namespace Core.Application.Common.Options;

/// <summary>
/// Google sign-in (Phase 9). <c>ClientId</c> is the OAuth 2.0 Web client id from the Google Cloud console. It is
/// a PUBLIC identifier (the browser needs it to start Google Identity Services and it is the expected
/// <c>aud</c> of every ID token), not a secret, and the ID-token flow needs no client secret at all, so it lives
/// in configuration (<c>GoogleSignIn__ClientId</c>) and not in an <c>AppIntegration</c> row. Empty (the shipped
/// default) switches the feature off completely: the endpoints answer 403 <c>Feature.Disabled</c>, the public
/// <c>GET /settings</c> reports <c>googleSignIn: false</c> and the client never loads Google's script.
/// </summary>
public sealed class GoogleSignInOptions
{
    public const string SectionName = "GoogleSignIn";

    public string ClientId { get; init; } = string.Empty;
}
