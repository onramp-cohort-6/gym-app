using Core.Domain.Changelog;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IChangelogRepository
{
    Task<ChangelogRelease?> GetByIdWithEntriesAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByVersionAsync(string version, CancellationToken cancellationToken = default);
    Task<bool> ExistsByVersionAsync(string version, Guid excludingReleaseId, CancellationToken cancellationToken = default);
    Task<(List<ChangelogRelease> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, CancellationToken cancellationToken = default);
    void Add(ChangelogRelease release);
    void Remove(ChangelogRelease release);
    void AddEntry(ChangelogEntry entry);
    void RemoveEntry(ChangelogEntry entry);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
