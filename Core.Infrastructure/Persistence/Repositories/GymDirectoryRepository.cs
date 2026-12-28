using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

/// <summary>
/// The public directory read. It is anonymous and crosses gyms, so it opens the tenancy bypass, and only around its own
/// queries. Every query starts from <see cref="Listed"/> or an id that passed it, and selects public columns only.
/// </summary>
public sealed class GymDirectoryRepository(CoreDbContext dbContext, ITenantScope tenantScope) : IGymDirectoryRepository
{
    private const string ListReason = "public gym directory: list of listed gyms, public fields only";
    private const string ProfileReason = "public gym directory: profile of one listed gym, public fields only";

    /// <summary>The public columns of a listed gym. A hidden phone is already null here: it never leaves the database.</summary>
    private sealed class ListedGym
    {
        public Guid GymId { get; init; }
        public string Name { get; init; } = null!;
        public string? LogoUrl { get; init; }
        public string? Description { get; init; }
        public string City { get; init; } = null!;
        public string? Area { get; init; }
        public string Address { get; init; } = null!;
        public decimal Latitude { get; init; }
        public decimal Longitude { get; init; }
        public string? Phone { get; init; }
    }

    /// <summary>
    /// The one definition of "in the directory". The required fields are checked on every read, because gym settings can
    /// clear them after the gym was listed.
    /// </summary>
    private IQueryable<ListedGym> Listed() =>
        from s in dbContext.GymSettings.AsNoTracking()
        join w in dbContext.Workspaces.AsNoTracking() on s.WorkspaceId equals w.Id
        where s.IsListed
              && w.Kind == WorkspaceKind.Managed && w.IsActive && !w.IsSuspended
              && s.City != null && s.City.Trim() != ""
              && s.Address != null && s.Address.Trim() != ""
              && s.Latitude != null && s.Longitude != null
        select new ListedGym
        {
            GymId = w.Id,
            Name = w.DisplayName == null || w.DisplayName.Trim() == "" ? w.Name : w.DisplayName,
            LogoUrl = w.LogoUrl,
            Description = s.Description,
            City = s.City,
            Area = s.Area,
            Address = s.Address,
            Latitude = s.Latitude.Value,
            Longitude = s.Longitude.Value,
            Phone = s.ShowPhone ? s.Phone : null,
        };

    public async Task<(List<DirectoryGymRowDto> Items, int TotalCount)> ListAsync(
        string? search, IReadOnlyList<string> searchCityCodes, string? city, string? area, PageRequest page,
        CancellationToken cancellationToken = default)
    {
        using var bypass = tenantScope.Bypass(ListReason);
        var query = Listed();

        if (city is not null)
            query = query.Where(g => g.City == city);

        if (area is not null)
        {
            var pattern = SearchPattern.Contains(area);
            query = query.Where(g => g.Area != null && EF.Functions.ILike(g.Area, pattern, "\\"));
        }

        if (search is not null)
        {
            var pattern = SearchPattern.Contains(search);
            query = query.Where(g => EF.Functions.ILike(g.Name, pattern, "\\")
                || (g.Area != null && EF.Functions.ILike(g.Area, pattern, "\\"))
                || searchCityCodes.Contains(g.City));
        }

        var total = await query.CountAsync(cancellationToken);
        // A huge page number would overflow the offset; there is nothing there anyway.
        if ((long)(page.Page - 1) * page.PageSize >= total)
            return ([], total);

        var items = await query
            .OrderBy(g => g.Name).ThenBy(g => g.GymId)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Select(g => new DirectoryGymRowDto(g.GymId, g.Name, g.LogoUrl, g.City, g.Area))
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public async Task<DirectoryGymDto?> GetAsync(Guid gymId, CancellationToken cancellationToken = default)
    {
        using var bypass = tenantScope.Bypass(ProfileReason);
        var gym = await Listed().Where(g => g.GymId == gymId).FirstOrDefaultAsync(cancellationToken);
        if (gym is null)
            return null;

        var hours = await dbContext.GymOpeningHours.AsNoTracking()
            .Where(h => h.WorkspaceId == gymId)
            .Select(h => new GymOpeningHoursDto(h.DayOfWeek, h.OpensAt, h.ClosesAt))
            .ToListAsync(cancellationToken);
        var amenities = await dbContext.GymAmenities.AsNoTracking()
            .Where(a => a.WorkspaceId == gymId)
            .Select(a => a.Code)
            .ToListAsync(cancellationToken);

        return new DirectoryGymDto(
            gym.GymId, gym.Name, gym.LogoUrl, gym.Description, gym.City, gym.Area, gym.Address, gym.Latitude, gym.Longitude,
            hours, amenities, gym.Phone);
    }
}
