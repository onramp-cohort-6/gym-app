using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceSettings;

/// <summary>
/// The branding and settings of the caller's session workspace (<c>GET /workspaces/mine/settings</c>).
/// Platform admin or an Admin-level member of that workspace; other members read the branding
/// through <c>GET /auth/my-workspaces</c>.
/// </summary>
public sealed record GetWorkspaceSettingsQuery : IQuery<WorkspaceSettingsResponse>;

/// <summary>
/// <c>Name</c> is the workspace's own name (renamed through <c>PUT /workspaces/{id}</c>);
/// <c>DisplayName</c>, <c>LogoUrl</c>, <c>TimeZone</c> (IANA id) and <c>Currency</c> (ISO 4217) are null until set.
/// </summary>
public sealed record WorkspaceSettingsResponse(
    Guid WorkspaceId,
    string Name,
    string? DisplayName,
    string? LogoUrl,
    string? TimeZone,
    string? Currency);
