using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetStaffShortcuts;

/// <summary>
/// The staff home counts of the session gym (<c>GET /staff/shortcuts</c>). The caller needs <c>bookings.manage</c>,
/// <c>shop.fulfil</c> or <c>checkin.manage</c> (403 <c>Staff.NoShortcuts</c> otherwise); a count is null without its permission.
/// A Personal workspace is 403 <c>Gym.NotAGym</c>.
/// </summary>
public sealed record GetStaffShortcutsQuery : IQuery<StaffShortcutsDto>;
