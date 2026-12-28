using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetGymDashboard;

/// <summary>
/// The dashboard tiles of the session gym (<c>GET /gyms/mine/dashboard</c>). Needs <c>dashboard.access</c>; a Personal
/// workspace is 403 <c>Gym.NotAGym</c>. "Today" is the gym's local date. Dues and comeback numbers are 0 until their
/// tables exist.
/// </summary>
public sealed record GetGymDashboardQuery : IQuery<GymDashboardDto>;
