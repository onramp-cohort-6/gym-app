namespace Core.Application.Common.Policy;

/// <summary>The services the registry tracks: the four delivery services plus external sign-in providers.</summary>
public enum ServiceKind
{
    Email,
    Sms,
    WhatsApp,
    Push,
    GoogleSignIn
}
