using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;
using Core.Domain.Identity;

namespace Core.Infrastructure.Identity;

public sealed class MfaChallengeTokenService(IOptions<JwtOptions> jwtOptions) : IMfaChallengeTokenService
{
    private const string ChallengeAudience = "mfa-challenge";
    private const string PurposeClaimType = "purpose";
    private const string PurposeClaimValue = "mfa_challenge";
    private const string AvailableChannelsClaimType = "available_channels";
    private const string PreferredChannelClaimType = "preferred_channel";

    public string GenerateChallengeToken(Guid userId, IReadOnlyList<MfaChannel> availableChannels, MfaChannel preferredChannel)
    {
        var jwt = jwtOptions.Value;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(PurposeClaimType, PurposeClaimValue),
            new(AvailableChannelsClaimType, string.Join(',', availableChannels)),
            new(PreferredChannelClaimType, preferredChannel.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: ChallengeAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public Guid? ValidateChallengeToken(string token) => ValidateChallenge(token)?.UserId;

    public MfaChallengeInfo? ValidateChallenge(string token)
    {
        var jwt = jwtOptions.Value;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key));

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = ChallengeAudience,
            IssuerSigningKey = key
        };

        try
        {
            // Default JwtSecurityTokenHandler remaps short JWT claim names (e.g. "sub") to long
            // legacy WS-* claim URIs on the resulting principal — disable that so FindFirst(...)
            // can look up claims by their actual JWT names.
            var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
            var principal = handler.ValidateToken(token, validationParameters, out var validatedToken);

            if (validatedToken is not JwtSecurityToken jwtToken ||
                !jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.OrdinalIgnoreCase))
                return null;

            if (principal.FindFirst(PurposeClaimType)?.Value != PurposeClaimValue)
                return null;

            var sub = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            var jti = principal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
            return Guid.TryParse(sub, out var userId) && Guid.TryParse(jti, out var tokenId)
                ? new MfaChallengeInfo(userId, tokenId, new DateTimeOffset(jwtToken.ValidTo, TimeSpan.Zero))
                : null;
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException or FormatException)
        {
            return null;
        }
    }
}
