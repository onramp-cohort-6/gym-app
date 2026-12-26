using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.MyProfile.UpdateMyPreferences;

/// <summary>
/// The caller's switches in the session gym (<c>PUT /me/preferences</c>); null stays unchanged. The push and in-app
/// switches are accepted but not saved until M10.0-B adds their columns: the answer always shows both as on.
/// </summary>
public sealed record UpdateMyPreferencesCommand(
    bool? LookingForPartner, bool? ShowOnLeaderboard, bool? PushEnabled, bool? InAppEnabled) : ICommand<PreferencesDto>;
