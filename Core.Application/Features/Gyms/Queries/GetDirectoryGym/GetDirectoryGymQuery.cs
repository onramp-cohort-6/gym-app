using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetDirectoryGym;

/// <summary>
/// The public profile of a listed gym (<c>GET /directory/gyms/{gymId}</c>). Public. Any gym that is not in the directory
/// is the same 404 <c>Directory.GymNotFound</c>, whether it exists or not.
/// </summary>
public sealed record GetDirectoryGymQuery(Guid GymId) : IQuery<DirectoryGymDto>, IPublicRequest;
