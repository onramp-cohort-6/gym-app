using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Commands.RejectJoin;

/// <summary>
/// Staff reject a Pending join request (<c>POST /gyms/mine/members/{userId}/reject</c>, <c>checkin.manage</c>). The optional
/// <paramref name="Reason"/> (max 200) goes only into the member's notification; it is not stored. The person may ask again.
/// </summary>
public sealed record RejectJoinCommand(Guid UserId, string? Reason) : ICommand<JoinDecisionDto>;
