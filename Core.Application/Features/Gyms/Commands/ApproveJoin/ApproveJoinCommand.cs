using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Commands.ApproveJoin;

/// <summary>
/// Staff approve a Pending join request of the session gym (<c>POST /gyms/mine/members/{userId}/approve</c>,
/// <c>checkin.manage</c>): the membership becomes Active. 404 <c>Member.NotFound</c> for a user with no membership in this
/// gym, 409 <c>Member.NotPending</c> when the request was already decided.
/// </summary>
public sealed record ApproveJoinCommand(Guid UserId) : ICommand<JoinDecisionDto>;
