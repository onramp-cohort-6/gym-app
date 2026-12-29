using Core.Application.Common.Paging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Changelog;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class ChangelogRepository(CoreDbContext db, ILogger<ChangelogRepository> logger) : IChangelogRepository
{
    public async Task<ChangelogRelease?> GetByIdWithEntriesAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.ChangelogReleases
                .Include(r => r.Entries)
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. Id={Id}", nameof(ChangelogRepository), nameof(GetByIdWithEntriesAsync), id);
            throw;
        }
    }

    public async Task<bool> ExistsByVersionAsync(string version, CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.ChangelogReleases.AnyAsync(r => r.Version == version, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. Version={Version}", nameof(ChangelogRepository), nameof(ExistsByVersionAsync), version);
            throw;
        }
    }

    public async Task<bool> ExistsByVersionAsync(string version, Guid excludingReleaseId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.ChangelogReleases.AnyAsync(r => r.Version == version && r.Id != excludingReleaseId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. Version={Version}, ExcludingReleaseId={ExcludingReleaseId}", nameof(ChangelogRepository), nameof(ExistsByVersionAsync), version, excludingReleaseId);
            throw;
        }
    }

    public async Task<(List<ChangelogRelease> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = db.ChangelogReleases.AsNoTracking();

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(r => r.ReleasedAt)
                .Skip(PageRequest.SkipFor(page, pageSize))
                .Take(pageSize)
                .Include(r => r.Entries.OrderBy(e => e.SortOrder))
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. Page={Page}, PageSize={PageSize}", nameof(ChangelogRepository), nameof(GetPagedAsync), page, pageSize);
            throw;
        }
    }

    public void Add(ChangelogRelease release)
    {
        try
        {
            db.ChangelogReleases.Add(release);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. ReleaseId={ReleaseId}", nameof(ChangelogRepository), nameof(Add), release.Id);
            throw;
        }
    }

    public void Remove(ChangelogRelease release)
    {
        try
        {
            db.ChangelogReleases.Remove(release);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. ReleaseId={ReleaseId}", nameof(ChangelogRepository), nameof(Remove), release.Id);
            throw;
        }
    }

    public void AddEntry(ChangelogEntry entry)
    {
        try
        {
            db.ChangelogEntries.Add(entry);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. EntryId={EntryId}", nameof(ChangelogRepository), nameof(AddEntry), entry.Id);
            throw;
        }
    }

    public void RemoveEntry(ChangelogEntry entry)
    {
        try
        {
            db.ChangelogEntries.Remove(entry);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. EntryId={EntryId}", nameof(ChangelogRepository), nameof(RemoveEntry), entry.Id);
            throw;
        }
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(ChangelogRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
