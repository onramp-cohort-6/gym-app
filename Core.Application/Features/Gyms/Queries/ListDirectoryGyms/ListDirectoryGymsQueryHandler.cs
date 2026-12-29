using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Gyms;

namespace Core.Application.Features.Gyms.Queries.ListDirectoryGyms;

public sealed class ListDirectoryGymsQueryHandler(IGymDirectoryRepository directory)
    : IRequestHandler<ListDirectoryGymsQuery, Result<PagedResponse<DirectoryGymRowDto>>>
{
    public async Task<Result<PagedResponse<DirectoryGymRowDto>>> Handle(ListDirectoryGymsQuery request, CancellationToken cancellationToken)
    {
        var page = PageRequest.From(request.Page, request.PageSize);
        var city = PageRequest.NormalizeSearch(request.City);
        if (city is not null && !DirectoryCatalog.Cities.Any(c => c.Code == city))
            return Result<PagedResponse<DirectoryGymRowDto>>.Success(PagedResponse<DirectoryGymRowDto>.Create([], page, 0));

        var search = PageRequest.NormalizeSearch(request.Search);
        // City names live in the catalog, not in the database, in both languages.
        List<string> searchCityCodes = search is null
            ? []
            : DirectoryCatalog.Cities
                .Where(c => c.NameEn.Contains(search, StringComparison.OrdinalIgnoreCase) || c.NameAr.Contains(search, StringComparison.OrdinalIgnoreCase))
                .Select(c => c.Code)
                .ToList();

        var (items, total) = await directory.ListAsync(
            search, searchCityCodes, city, PageRequest.NormalizeSearch(request.Area), page, cancellationToken);
        return Result<PagedResponse<DirectoryGymRowDto>>.Success(PagedResponse<DirectoryGymRowDto>.Create(items, page, total));
    }
}
