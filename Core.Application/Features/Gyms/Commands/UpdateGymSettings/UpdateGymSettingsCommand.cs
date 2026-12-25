using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Commands.UpdateGymSettings;

/// <summary>
/// Replaces the gym settings of the session gym (<c>PUT /gyms/mine/settings</c>). Platform admin or an Admin-level member.
/// Every field is required: a missing <c>joinRequiresApproval</c> is a 422 and changes nothing (it is never read as false).
/// Radius 25 to 1000 m (422 <c>GymSettings.RadiusOutOfRange</c>). The daily point cap is fixed in V1 and is not here.
/// </summary>
public sealed record UpdateGymSettingsCommand(UpdateGymSettingsRequest Settings) : ICommand<GymSettingsDto>;
