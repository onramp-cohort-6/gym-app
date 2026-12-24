using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.MyProfile.GetMyInviteCode;

/// <summary>
/// The caller's invite code in the session gym (<c>GET /me/invite-code</c>). A command, because the first call makes
/// the code and stores it.
/// </summary>
public sealed record GetMyInviteCodeCommand : ICommand<InviteCodeDto>;
