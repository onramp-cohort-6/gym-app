using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetDirectoryOptions;

/// <summary>The fixed city and amenity lists (<c>GET /directory/options</c>). Public.</summary>
public sealed record GetDirectoryOptionsQuery : IQuery<DirectoryOptionsDto>, IPublicRequest;
