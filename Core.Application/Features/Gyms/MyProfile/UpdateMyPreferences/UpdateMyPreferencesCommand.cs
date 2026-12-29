using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.MyProfile.UpdateMyPreferences;

/// <summary>
/// The caller's switches in the session gym (<c>PUT /me/preferences</c>); null stays unchanged. All four
/// switches are saved per gym.
/// </summary>
public sealed record UpdateMyPreferencesCommand(
    bool? LookingForPartner, bool? ShowOnLeaderboard, bool? PushEnabled, bool? InAppEnabled) : ICommand<PreferencesDto>;
