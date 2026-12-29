using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Commands.LeaveGym;

/// <summary>
/// The caller leaves the session gym (<c>POST /gyms/mine/leave</c>). The Active membership becomes Left, <c>LeftAt</c> is set once
/// and, when <paramref name="HideMyContent"/> is true, <c>ContentHiddenAt</c> in the same save. Neither is written again later.
/// </summary>
public sealed record LeaveGymCommand(bool HideMyContent) : ICommand<LeaveGymDto>;
