using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;

namespace Core.Infrastructure.Identity;

public sealed class JwtTokenProvider(IOptions<JwtOptions> jwtOptions) : IJwtTokenProvider
{
    public string GenerateSupportSessionToken(Guid userId, string? email, IList<string> permissions, Guid sessionId, Guid workspaceId, Guid actingRoleId, int roleLevel, TimeSpan lifetime)
    {
        var jwt = jwtOptions.Value;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("sid", sessionId.ToString()),
            new("role_level", roleLevel.ToString()),
            new("workspace_id", workspaceId.ToString()),
            new("support_session", "true"),
            new("acting_role", actingRoleId.ToString()),
        };
        if (!string.IsNullOrWhiteSpace(email))
            claims.Add(new Claim(JwtRegisteredClaimNames.Email, email));
        foreach (var permission in permissions)
            claims.Add(new Claim("permission", permission));

        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: claims,
            expires: DateTime.UtcNow.Add(lifetime),
            signingCredentials: credentials);
        token.Payload[JwtRegisteredClaimNames.Iat] = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateToken(Guid userId, string? email, IList<string> permissions, Guid sessionId, Guid workspaceId, int roleLevel, bool isPlatformAdmin, bool mustChangeCredentials, bool mustChangePassword = false)
    {
        var jwt = jwtOptions.Value;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("sid", sessionId.ToString()),
            new("role_level", roleLevel.ToString()),
            new("workspace_id", workspaceId.ToString())
        };

        if (isPlatformAdmin)
        {
            claims.Add(new Claim("platform_admin", "true"));
        }

        // Lets the client route a flagged session straight to the credentials-change
        // screen — enforcement itself happens server-side per request (the flag is
        // re-read from the DB), this claim is purely a UX hint.
        if (mustChangeCredentials)
        {
            claims.Add(new Claim("must_change_credentials", "true"));
        }

        // Same idea for the "password only" level: a UX hint at issuance time (the 403
        // Auth.PasswordChangeRequired is the enforcement and is re-read from the DB per request).
        if (mustChangePassword)
        {
            claims.Add(new Claim("must_change_password", "true"));
        }

        // Username-only users (S4b) have no email: the claim is simply absent.
        if (!string.IsNullOrWhiteSpace(email))
        {
            claims.Add(new Claim(JwtRegisteredClaimNames.Email, email));
        }

        foreach (var permission in permissions)
        {
            claims.Add(new Claim("permission", permission));
        }

        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(jwt.ExpiresInMinutes),
            signingCredentials: credentials);

        // The convenience ctor does NOT populate iat (JwtPayload.IssuedAt is read-only) —
        // write the payload entry directly so it serializes as a numeric claim. JWT
        // validation (Program.cs OnTokenValidated) orders tokens against
        // AppSettings.TokensValidAfter by this value for the revoke-all-sessions cutoff.
        token.Payload[JwtRegisteredClaimNames.Iat] = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
