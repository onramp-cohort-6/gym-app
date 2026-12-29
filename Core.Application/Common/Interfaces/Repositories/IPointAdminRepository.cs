using Core.Application.Common;
using Core.Domain.Points;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>Point rules and double-points windows of the session gym (M4.9-B). Subject to the tenancy filter: only the session gym is visible.</summary>
public interface IPointAdminRepository
{
    Task<IReadOnlyList<PointRule>> ListRulesAsync(CancellationToken cancellationToken = default);

    /// <summary>A tracked rule by its code, or null.</summary>
    Task<PointRule?> GetRuleAsync(string code, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DoublePointsWindow>> ListWindowsAsync(CancellationToken cancellationToken = default);

    /// <summary>A tracked window, or null.</summary>
    Task<DoublePointsWindow?> GetWindowAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>True when another window (not <paramref name="exceptId"/>) overlaps the period: it starts before this one ends and ends after this one starts.</summary>
    Task<bool> WindowOverlapsAsync(DateTimeOffset startsAt, DateTimeOffset endsAt, Guid? exceptId, CancellationToken cancellationToken = default);

    void AddWindow(DoublePointsWindow window);

    void RemoveWindow(DoublePointsWindow window);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Runs <paramref name="work"/> in one transaction holding the gym's window lock, so two requests cannot both pass the overlap check.</summary>
    Task<Result<T>> RunWindowExclusiveAsync<T>(Guid workspaceId, Func<Task<Result<T>>> work, CancellationToken cancellationToken = default);
}
