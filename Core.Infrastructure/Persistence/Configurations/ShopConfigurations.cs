using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Domain.Points;
using Core.Domain.Shop;

namespace Core.Infrastructure.Persistence.Configurations;

// M6.0-B: gym shop (ER v4.2, Module 6). Every table belongs to one gym (cascade from Workspaces). Links to Users
// and between shop tables use NO ACTION: reservations are history and are never deleted by accident, and a gym
// delete still cascades because PostgreSQL checks NO ACTION only at the end of the statement.

public sealed class ShopCategoryConfiguration : IEntityTypeConfiguration<ShopCategory>
{
    public void Configure(EntityTypeBuilder<ShopCategory> builder)
    {
        builder.ToTable("ShopCategories");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Name).IsRequired().HasMaxLength(ShopCategory.NameMaxLength);
        builder.Property(x => x.SortOrder).IsRequired().HasDefaultValue(0);
        builder.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);

        // The API answers 409 Shop.CategoryNameTaken.
        builder.HasIndex(x => new { x.WorkspaceId, x.Name }).IsUnique();
    }
}

public sealed class ShopItemConfiguration : IEntityTypeConfiguration<ShopItem>
{
    public void Configure(EntityTypeBuilder<ShopItem> builder)
    {
        builder.ToTable("ShopItems", t =>
        {
            t.HasCheckConstraint("CK_ShopItems_Price", "\"Price\" >= 0");
            t.HasCheckConstraint("CK_ShopItems_PointsPrice", "\"PointsPrice\" IS NULL OR \"PointsPrice\" > 0");
            t.HasCheckConstraint("CK_ShopItems_StockQuantity", "\"StockQuantity\" IS NULL OR \"StockQuantity\" >= 0");
            t.HasCheckConstraint("CK_ShopItems_MaxPerReservation", "\"MaxPerReservation\" >= 1");
            t.HasCheckConstraint("CK_ShopItems_ReservationValidHours", "\"ReservationValidHours\" >= 1");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ShopCategory>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<MediaAsset>().WithMany().HasForeignKey(x => x.MediaAssetId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Name).IsRequired().HasMaxLength(ShopItem.NameMaxLength);
        builder.Property(x => x.Description).HasMaxLength(ShopItem.DescriptionMaxLength);
        builder.Property(x => x.Price).HasPrecision(18, 2);
        builder.Property(x => x.TrackStock).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.MaxPerReservation).IsRequired().HasDefaultValue(ShopItem.DefaultMaxPerReservation);
        builder.Property(x => x.ReservationValidHours).IsRequired().HasDefaultValue(ShopItem.DefaultReservationValidHours);
        builder.Property(x => x.MemberMayCancel).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);

        builder.HasIndex(x => new { x.WorkspaceId, x.CategoryId });
    }
}

public sealed class ShopReservationConfiguration : IEntityTypeConfiguration<ShopReservation>
{
    public void Configure(EntityTypeBuilder<ShopReservation> builder)
    {
        builder.ToTable("ShopReservations", t =>
        {
            t.HasCheckConstraint("CK_ShopReservations_Quantity", "\"Quantity\" >= 1");
            t.HasCheckConstraint("CK_ShopReservations_PointsSpent", "\"PointsSpent\" >= 0");
            t.HasCheckConstraint("CK_ShopReservations_CounterSpendsNoPoints", "\"PayWith\" <> 'Counter' OR \"PointsSpent\" = 0");
            t.HasCheckConstraint("CK_ShopReservations_ExpiresAt", "\"ExpiresAt\" > \"ReservedAt\"");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.HandledByUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<ShopItem>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<PointTransaction>().WithMany().HasForeignKey(x => x.SpendTransactionId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired()
            .HasDefaultValue(ShopReservationStatus.Reserved);
        builder.Property(x => x.PayWith).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.PointsSpent).IsRequired().HasDefaultValue(0);

        // R-0042: the number is unique within the gym. One spend row pays for at most one reservation.
        builder.HasIndex(x => new { x.WorkspaceId, x.ReservationNumber }).IsUnique();
        builder.HasIndex(x => x.SpendTransactionId).IsUnique().HasFilter("\"SpendTransactionId\" IS NOT NULL");

        // The member's own list, the staff queue, and the expiry job.
        builder.HasIndex(x => new { x.WorkspaceId, x.UserId, x.ReservedAt });
        builder.HasIndex(x => new { x.WorkspaceId, x.Status, x.ExpiresAt });
        builder.HasIndex(x => x.ItemId);
    }
}
