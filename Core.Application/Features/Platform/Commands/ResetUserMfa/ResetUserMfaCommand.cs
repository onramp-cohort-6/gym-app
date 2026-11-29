using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Platform.Commands.ResetUserMfa;

/// <summary>
/// Resets every MFA method and recovery code of a user and revokes their sessions. Platform
/// admin always; an Admin-level member of the organisation only when the platform admin
/// delegated MFA reset to it, and only for an ordinary member, never another admin. The
/// platform admin's own MFA cannot be reset through the API.
/// </summary>
public sealed record ResetUserMfaCommand(Guid UserId) : ICommand;
