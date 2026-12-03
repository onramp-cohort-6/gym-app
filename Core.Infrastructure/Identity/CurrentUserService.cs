using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Http;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Identity;

public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? UserId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User?.Claims
                .FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub || c.Type == ClaimTypes.NameIdentifier)
                ?.Value;

            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public string? Email =>
        _httpContextAccessor.HttpContext?.User?.Claims
            .FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value
        ?? _httpContextAccessor.HttpContext?.User?.Claims
            .FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Email)?.Value;

    public Guid? SessionId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User?.Claims
                .FirstOrDefault(c => c.Type == "sid")?.Value;

            return Guid.TryParse(value, out var sessionId) ? sessionId : null;
        }
    }

    public Guid? WorkspaceId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User?.Claims
                .FirstOrDefault(c => c.Type == "workspace_id")?.Value;

            return Guid.TryParse(value, out var workspaceId) ? workspaceId : null;
        }
    }

    public bool IsSupportSession =>
        _httpContextAccessor.HttpContext?.User?.Claims.Any(c => c.Type == "support_session" && c.Value == "true") == true;

    public Guid? ActingRoleId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User?.Claims
                .FirstOrDefault(c => c.Type == "acting_role")?.Value;

            return Guid.TryParse(value, out var roleId) ? roleId : null;
        }
    }

    public Guid? ApiKeyId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User?.Claims
                .FirstOrDefault(c => c.Type == "api_key_id")?.Value;

            return Guid.TryParse(value, out var apiKeyId) ? apiKeyId : null;
        }
    }

    public string? IpAddress =>
        _httpContextAccessor.HttpContext?.Connection?.RemoteIpAddress?.ToString();

    public string? UserAgent =>
        _httpContextAccessor.HttpContext?.Request?.Headers["User-Agent"].ToString();
}
