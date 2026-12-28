using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetGymListing;

/// <summary>
/// The directory listing of the session gym (<c>GET /gyms/mine/listing</c>). Platform admin or an Admin-level member
/// (403 <c>Workspace.NotAdmin</c>). A gym that has no settings row yet answers the defaults: not listed.
/// </summary>
public sealed record GetGymListingQuery : IQuery<GymListingDto>;
