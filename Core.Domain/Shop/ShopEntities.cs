using Core.Domain.Common;

namespace Core.Domain.Shop;

/// <summary>State of a shop reservation (ER: <c>ShopReservations.Status</c>).</summary>
public enum ShopReservationStatus
{
    Reserved = 1,
    Collected = 2,
    Cancelled = 3,

    /// <summary>The valid time ran out before the member collected the item.</summary>
    Expired = 4,
}

/// <summary>How the member pays for a reservation (ER: <c>ShopReservations.PayWith</c>).</summary>
public enum ShopPayWith
{
    /// <summary>Paid at the counter; staff record the money in the accounting module.</summary>
    Counter = 1,

    /// <summary>Paid with points, taken at reservation time.</summary>
    Points = 2,
}

/// <summary>A group of shop products (Shakes, Snacks, Supplements, Merchandise).</summary>
public sealed class ShopCategory : AuditableEntity, IGymScoped
{
    public const int NameMaxLength = 100;

    public Guid WorkspaceId { get; set; }

    /// <summary>Unique within the gym.</summary>
    public string Name { get; set; } = null!;

    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>A product members can reserve. Reservations are the only way to buy: there are no in-app payments.</summary>
public sealed class ShopItem : AuditableEntity, IGymScoped
{
    public const int NameMaxLength = 150;
    public const int DescriptionMaxLength = 2000;
    public const int DefaultMaxPerReservation = 3;
    public const int DefaultReservationValidHours = 48;

    public Guid WorkspaceId { get; set; }
    public Guid CategoryId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }

    /// <summary>The product photo (a media asset of the same gym).</summary>
    public Guid? MediaAssetId { get; set; }

    /// <summary>The counter price, in the gym's currency.</summary>
    public decimal Price { get; set; }

    /// <summary>Set: the product can also be bought with this many points.</summary>
    public int? PointsPrice { get; set; }

    public bool TrackStock { get; set; }

    /// <summary>Units left. Only meaningful while <see cref="TrackStock"/> is on.</summary>
    public int? StockQuantity { get; set; }

    public int MaxPerReservation { get; set; } = DefaultMaxPerReservation;

    /// <summary>Hours a reservation stays valid before it expires.</summary>
    public int ReservationValidHours { get; set; } = DefaultReservationValidHours;

    /// <summary>The member may cancel their own reservation of this product.</summary>
    public bool MemberMayCancel { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>A member's reservation of a product, to be collected at the counter.</summary>
public sealed class ShopReservation : AuditableEntity, IGymScoped
{
    public Guid WorkspaceId { get; set; }

    /// <summary>Counts up per gym and is shown as R-0042. Unique with the gym.</summary>
    public int ReservationNumber { get; set; }

    public Guid UserId { get; set; }
    public Guid ItemId { get; set; }
    public int Quantity { get; set; }
    public ShopReservationStatus Status { get; set; } = ShopReservationStatus.Reserved;
    public ShopPayWith PayWith { get; set; }

    /// <summary>Points taken at reservation. 0 when paid at the counter.</summary>
    public int PointsSpent { get; set; }

    /// <summary>The ledger row that took the points. Null when paid at the counter.</summary>
    public Guid? SpendTransactionId { get; set; }

    public DateTimeOffset ReservedAt { get; set; }

    /// <summary><see cref="ReservedAt"/> plus the product's valid hours.</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? CollectedAt { get; set; }

    /// <summary>Staff member who handed the item over or cancelled the reservation.</summary>
    public Guid? HandledByUserId { get; set; }

    /// <summary>The counter payment record. Plain id for now: <c>PaymentRecords</c> belongs to the accounting module, which adds the foreign key.</summary>
    public Guid? PaymentRecordId { get; set; }
}
