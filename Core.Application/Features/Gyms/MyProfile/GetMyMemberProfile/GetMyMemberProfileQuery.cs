using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.MyProfile.GetMyMemberProfile;

/// <summary>The caller's own profile in the session gym (<c>GET /me/profile</c>). Never writes.</summary>
public sealed record GetMyMemberProfileQuery : IQuery<MyProfileDto>;
