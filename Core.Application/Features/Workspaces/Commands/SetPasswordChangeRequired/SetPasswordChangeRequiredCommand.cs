using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Commands.SetPasswordChangeRequired;

/// <summary>
/// Managed organisations only. <c>Required = true</c> stamps "password change required since =
/// now": every member whose password was last set before that moment must choose a new one at
/// their next request. <c>Required = false</c> clears the stamp and frees everyone.
/// Platform admin or an Admin-level member of the workspace. Stays reachable while a password
/// change is required (an admin whose own password predates the stamp must still be able to
/// lift it); the handler still checks who is calling.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.WorkspacePasswordPolicy)]
public sealed record SetPasswordChangeRequiredCommand(Guid WorkspaceId, bool Required) : ICommand, IAllowDuringPasswordChange;
