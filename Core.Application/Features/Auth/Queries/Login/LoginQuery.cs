using System.Text.Json.Serialization;
using Core.Application.Common.Cqrs;
using Core.Domain.Identity;

namespace Core.Application.Features.Auth.Queries.Login;

public sealed record LoginQuery(
    string? Email,
    string Password,
    string? Identifier = null) : IQuery<AuthTokenResponse>
{
    /// <summary>The email or username typed: <c>identifier</c> when present, otherwise the legacy <c>email</c> field.</summary>
    [JsonIgnore]
    public string EffectiveIdentifier => !string.IsNullOrWhiteSpace(Identifier) ? Identifier : Email ?? string.Empty;
}

public sealed record AuthTokenResponse(
    string AccessToken,
    string RefreshToken,
    bool RequiresMfa = false,
    string? MfaChallengeToken = null,
    IReadOnlyList<MfaChannel>? AvailableChannels = null,
    MfaChannel? PreferredChannel = null,
    bool MustChangeCredentials = false,
    bool MustChangePassword = false);
