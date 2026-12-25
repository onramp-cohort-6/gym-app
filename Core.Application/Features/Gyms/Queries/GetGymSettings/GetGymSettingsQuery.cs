using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetGymSettings;

/// <summary>
/// The gym settings of the session gym (<c>GET /gyms/mine/settings</c>). Platform admin or an Admin-level member
/// (403 <c>Workspace.NotAdmin</c>). A gym that has no settings row yet answers the defaults.
/// </summary>
public sealed record GetGymSettingsQuery : IQuery<GymSettingsDto>;
