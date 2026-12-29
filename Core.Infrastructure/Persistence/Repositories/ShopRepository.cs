using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Domain.Media;
using Core.Domain.Shop;

namespace Core.Infrastructure.Persistence.Repositories;

/// <summary>Subject to the tenancy filter: only rows of the session gym are visible.</summary>
public sealed class ShopRepository(CoreDbContext dbContext) : IShopRepository
{
    public Task<ShopCategory?> GetCategoryAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.ShopCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<bool> CategoryNameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken = default)
    {
        var lowered = name.ToLower();
        return dbContext.ShopCategories.AnyAsync(c => c.Name.ToLower() == lowered && (exceptId == null || c.Id != exceptId), cancellationToken);
    }

    public Task<ShopItem?> GetItemAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.ShopItems.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public Task<List<ShopCategory>> ListCategoriesAsync(bool includeInactive, CancellationToken cancellationToken = default) =>
        dbContext.ShopCategories.AsNoTracking()
            .Where(c => includeInactive || c.IsActive)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);

    public async Task<(List<ShopItemWithPhoto> Rows, int TotalCount)> ListItemsAsync(
        Guid? categoryId, bool includeInactive, PageRequest page, CancellationToken cancellationToken = default)
    {
        var query = dbContext.ShopItems.AsNoTracking()
            .Where(i => (includeInactive || i.IsActive) && (categoryId == null || i.CategoryId == categoryId));

        var total = await query.CountAsync(cancellationToken);
        var rows = await (
                from item in query
                join category in dbContext.ShopCategories on item.CategoryId equals category.Id
                join media in dbContext.MediaAssets on item.MediaAssetId equals media.Id into photos
                from photo in photos.DefaultIfEmpty()
                orderby category.SortOrder, category.Name, category.Id, item.Name, item.Id
                select new { item, photo })
            .Skip(page.Skip).Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return (rows.Select(r => new ShopItemWithPhoto(r.item, r.photo)).ToList(), total);
    }

    public async Task<ShopItemWithPhoto?> GetItemWithPhotoAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await (
                from item in dbContext.ShopItems.AsNoTracking()
                where item.Id == id
                join media in dbContext.MediaAssets on item.MediaAssetId equals media.Id into photos
                from photo in photos.DefaultIfEmpty()
                select new { item, photo })
            .FirstOrDefaultAsync(cancellationToken);
        return row is null ? null : new ShopItemWithPhoto(row.item, row.photo);
    }

    public Task<MediaAsset?> GetUsableImageAsync(Guid mediaAssetId, CancellationToken cancellationToken = default) =>
        dbContext.MediaAssets.AsNoTracking().FirstOrDefaultAsync(
            a => a.Id == mediaAssetId && a.Kind == MediaKind.Image && (a.Status == MediaStatus.Uploaded || a.Status == MediaStatus.Processing || a.Status == MediaStatus.Ready),
            cancellationToken);

    public Task<ShopItem?> PeekItemAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.ShopItems.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<Result<T>> RunInTransactionAsync<T>(Func<Task<Result<T>>> work, CancellationToken cancellationToken = default)
    {
        // Retrying execution strategies refuse a user transaction unless it runs inside the strategy.
        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            // A retried attempt must not see the objects the failed one added (two tracked rows with one Id make EF throw).
            dbContext.ChangeTracker.Clear();
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            var result = await work();
            if (result.IsSuccess)
                await transaction.CommitAsync(cancellationToken);
            return result;
        });
    }

    public async Task<bool> TryTakeStockAsync(Guid itemId, int quantity, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        // One statement checks and subtracts, so two requests for the last unit cannot both pass.
        var changed = await dbContext.ShopItems
            .Where(i => i.Id == itemId && (!i.TrackStock || (i.StockQuantity != null && i.StockQuantity >= quantity)))
            .ExecuteUpdateAsync(s => s
                .SetProperty(i => i.StockQuantity, i => i.TrackStock ? i.StockQuantity - quantity : i.StockQuantity)
                .SetProperty(i => i.UpdatedAt, now), cancellationToken);
        return changed == 1;
    }

    public async Task<int?> TakeNextReservationNumberAsync(Guid workspaceId, CancellationToken cancellationToken = default)
    {
        var changed = await dbContext.GymSettings
            .Where(g => g.WorkspaceId == workspaceId)
            .ExecuteUpdateAsync(s => s.SetProperty(g => g.NextReservationNumber, g => g.NextReservationNumber + 1), cancellationToken);
        if (changed == 0)
            return null;

        // The UPDATE holds the row lock until this transaction ends, so nobody can move the counter between it and this read.
        var next = await dbContext.GymSettings.AsNoTracking()
            .Where(g => g.WorkspaceId == workspaceId).Select(g => g.NextReservationNumber).SingleAsync(cancellationToken);
        return next - 1;
    }

    public Task<ShopReservation?> GetReservationAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.ShopReservations.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<List<ShopReservationWithItem>> ListMyReservationsAsync(
        Guid userId, bool active, (DateTimeOffset ReservedAt, Guid Id)? after, int limit, CancellationToken cancellationToken = default)
    {
        var reserved = ShopReservationStatus.Reserved;
        var query = dbContext.ShopReservations.AsNoTracking().Where(r => r.UserId == userId && (active ? r.Status == reserved : r.Status != reserved));
        if (after is { } a)
            query = query.Where(r => r.ReservedAt < a.ReservedAt || (r.ReservedAt == a.ReservedAt && r.Id.CompareTo(a.Id) < 0));

        var rows = await (
                from r in query.OrderByDescending(r => r.ReservedAt).ThenByDescending(r => r.Id).Take(limit)
                join item in dbContext.ShopItems on r.ItemId equals item.Id
                join media in dbContext.MediaAssets on item.MediaAssetId equals media.Id into photos
                from photo in photos.DefaultIfEmpty()
                orderby r.ReservedAt descending, r.Id descending
                select new { r, item, photo })
            .ToListAsync(cancellationToken);
        return rows.Select(x => new ShopReservationWithItem(x.r, x.item, x.photo)).ToList();
    }

    public async Task<bool> TryCancelReservationAsync(Guid id, Guid? handledByUserId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var reserved = ShopReservationStatus.Reserved;
        var changed = await dbContext.ShopReservations
            .Where(r => r.Id == id && r.Status == reserved)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, ShopReservationStatus.Cancelled)
                .SetProperty(r => r.HandledByUserId, handledByUserId)
                .SetProperty(r => r.UpdatedAt, now), cancellationToken);
        return changed == 1;
    }

    public async Task<(List<StaffReservationRow> Rows, int TotalCount)> ListStaffReservationsAsync(
        ShopReservationStatus? status, PageRequest page, CancellationToken cancellationToken = default)
    {
        var reserved = ShopReservationStatus.Reserved;
        var query = dbContext.ShopReservations.AsNoTracking().Where(r => status == null || r.Status == status);
        var total = await query.CountAsync(cancellationToken);

        var rows = await (
                from r in query
                join item in dbContext.ShopItems on r.ItemId equals item.Id
                join media in dbContext.MediaAssets on item.MediaAssetId equals media.Id into photos
                from photo in photos.DefaultIfEmpty()
                join member in dbContext.Users on r.UserId equals member.Id
                join handler in dbContext.Users on r.HandledByUserId equals handler.Id into handlers
                from handler in handlers.DefaultIfEmpty()
                orderby r.Status == reserved ? 0 : 1,
                    r.Status == reserved ? r.ReservedAt : DateTimeOffset.MinValue,
                    r.ReservedAt descending, r.Id
                select new StaffReservationRow(r, item, photo, member.FirstName, member.LastName, member.Username,
                    handler.FirstName, handler.LastName, handler.Username))
            .Skip(page.Skip).Take(page.PageSize)
            .ToListAsync(cancellationToken);
        return (rows, total);
    }

    public async Task<bool> TryFulfilReservationAsync(Guid id, Guid handledByUserId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var reserved = ShopReservationStatus.Reserved;
        var changed = await dbContext.ShopReservations
            .Where(r => r.Id == id && r.Status == reserved)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, ShopReservationStatus.Collected)
                .SetProperty(r => r.CollectedAt, now)
                .SetProperty(r => r.HandledByUserId, handledByUserId)
                .SetProperty(r => r.UpdatedAt, now), cancellationToken);
        return changed == 1;
    }

    public Task<List<ShopReservation>> ListDueReservationsAsync(DateTimeOffset now, int limit, CancellationToken cancellationToken = default)
    {
        var reserved = ShopReservationStatus.Reserved;
        return dbContext.ShopReservations.AsNoTracking()
            .Where(r => r.Status == reserved && r.ExpiresAt <= now)
            .OrderBy(r => r.ExpiresAt).ThenBy(r => r.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> TryExpireReservationAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var reserved = ShopReservationStatus.Reserved;
        var changed = await dbContext.ShopReservations
            .Where(r => r.Id == id && r.Status == reserved)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, ShopReservationStatus.Expired)
                .SetProperty(r => r.UpdatedAt, now), cancellationToken);
        return changed == 1;
    }

    public Task ReturnStockAsync(Guid itemId, int quantity, DateTimeOffset now, CancellationToken cancellationToken = default) =>
        dbContext.ShopItems
            .Where(i => i.Id == itemId && i.TrackStock)
            .ExecuteUpdateAsync(s => s
                .SetProperty(i => i.StockQuantity, i => i.StockQuantity + quantity)
                .SetProperty(i => i.UpdatedAt, now), cancellationToken);

    public void Add(ShopReservation reservation) => dbContext.ShopReservations.Add(reservation);

    public void Add(ShopCategory category) => dbContext.ShopCategories.Add(category);

    public void Add(ShopItem item) => dbContext.ShopItems.Add(item);

    public async Task<bool> TrySaveCategoryAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}
