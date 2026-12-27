using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.PreviewJoin;

/// <summary>
/// Shows the gym behind a join code before the caller confirms (<c>POST /gyms/join/preview</c>). Writes nothing. A wrong,
/// unknown or inactive code, a Personal workspace and a gym that cannot take members all answer the same 404
/// <c>Gym.InvalidJoinCode</c> as the join itself, so the route cannot be used to find out which codes exist. A caller who
/// already has an Active or Pending membership gets 409 <c>Gym.AlreadyMember</c>. Only gym codes are known today; member
/// invite codes arrive with M1.14-B.
/// </summary>
public sealed record PreviewJoinQuery(string Code) : IQuery<JoinPreviewDto>;
