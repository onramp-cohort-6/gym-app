using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Platform.Commands.StartSupportSession;

/// <summary>
/// The platform admin (any organisation, any role) or a support user (only a granted
/// organisation and role) enters an organisation as the chosen role, finance data included.
/// The password is re-checked. The result is a SHORT access token with no refresh: it expires,
/// is attributable in the audit log, and cannot change account security (see
/// <see cref="IForbiddenInSupportSession"/>).
/// </summary>
public sealed record StartSupportSessionCommand(Guid WorkspaceId, Guid RoleId, string Password)
    : ICommand<StartSupportSessionResponse>, IForbiddenInSupportSession;

public sealed record StartSupportSessionResponse(string AccessToken, DateTimeOffset ExpiresAt, Guid WorkspaceId, Guid RoleId, string WorkspaceName, string RoleName);
