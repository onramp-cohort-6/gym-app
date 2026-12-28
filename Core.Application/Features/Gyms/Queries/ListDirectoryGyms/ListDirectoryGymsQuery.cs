using Core.Application.Common.Cqrs;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.ListDirectoryGyms;

/// <summary>
/// The listed gyms (<c>GET /directory/gyms</c>). Public. Filters all have to match; an unknown city code gives an empty
/// page.
/// </summary>
public sealed record ListDirectoryGymsQuery(string? Search, string? City, string? Area, int Page, int PageSize)
    : IQuery<PagedResponse<DirectoryGymRowDto>>, IPublicRequest;
