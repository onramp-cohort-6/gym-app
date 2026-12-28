using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Commands.RemoveGymMember;

/// <summary>
/// Staff remove an Active member of the session gym (<c>POST /gyms/mine/members/{userId}/remove</c>, <c>checkin.manage</c>): the
/// membership becomes Left and the person loses access on the next request. Only someone with a higher role number (a lower
/// level) than the person, an Admin for another Admin, or the platform admin may do it, never for oneself.
/// </summary>
public sealed record RemoveGymMemberCommand(Guid UserId, bool HideContent) : ICommand<MemberRemovedDto>;
