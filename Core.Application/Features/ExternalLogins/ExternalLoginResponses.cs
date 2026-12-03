namespace Core.Application.Features.ExternalLogins;

/// <summary>One linked external sign-in identity. <c>Email</c> is the provider's email at link time (display only).</summary>
public sealed record ExternalLoginDto(string Provider, string? Email, DateTimeOffset LinkedAt);

/// <summary>
/// The caller's sign-in methods. <c>HasPassword</c> is false for an account created by Google that never chose a
/// password; <c>CanUnlink</c> tells the UI whether unlinking would still leave the person a way in.
/// </summary>
public sealed record ExternalLoginsResponse(bool HasPassword, bool CanUnlink, IReadOnlyList<ExternalLoginDto> Logins);
