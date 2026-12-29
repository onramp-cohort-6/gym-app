using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>
/// The anonymous, cross-gym read behind the public directory (M1.22-B). Both methods see only gyms that are in the
/// directory (listed, a Managed workspace that is active and not suspended, with city, address and map location) and
/// return only public fields.
/// </summary>
public interface IGymDirectoryRepository
{
    /// <summary>
    /// One page of gyms ordered by public name, then id. <paramref name="search"/> is part of the name or the area, or
    /// the gym is in one of <paramref name="searchCityCodes"/>; <paramref name="city"/> is an exact code;
    /// <paramref name="area"/> is part of the area. Null means no filter.
    /// </summary>
    Task<(List<DirectoryGymRowDto> Items, int TotalCount)> ListAsync(
        string? search, IReadOnlyList<string> searchCityCodes, string? city, string? area, PageRequest page,
        CancellationToken cancellationToken = default);

    /// <summary>The public profile with its hours and amenities unordered, or null when the gym is not in the directory.</summary>
    Task<DirectoryGymDto?> GetAsync(Guid gymId, CancellationToken cancellationToken = default);
}
