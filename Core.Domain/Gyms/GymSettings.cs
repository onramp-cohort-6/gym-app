using Core.Domain.Common;

namespace Core.Domain.Gyms;

/// <summary>
/// Gym specific settings, one row per gym (the primary key is the workspace id). Gym scoped: the global
/// tenancy filter applies. The gym logo is <c>Workspace.LogoUrl</c> and its time zone is <c>Workspace.TimeZone</c>
/// (required for gyms: enforced where the row is created); neither is repeated here.
/// </summary>
public sealed class GymSettings : IGymScoped
{
    public const int DefaultCheckInRadiusMeters = 150;
    public const int DefaultDeclineWaitDays = 14;
    public const int DefaultPartnerRequestExpiryDays = 7;
    public const int DefaultDailyPointCap = 300;
    public const int DefaultBookingCancelWindowHours = 12;

    /// <summary>Primary key and foreign key to the gym.</summary>
    public Guid WorkspaceId { get; set; }

    /// <summary>The code members use to join this gym. Unique across all gyms.</summary>
    public string JoinCode { get; set; } = null!;

    /// <summary>False stops new members from joining with the code.</summary>
    public bool JoinCodeActive { get; set; } = true;

    /// <summary>Secret inside the printed check-in QR code. Unique; regenerable.</summary>
    public string CheckInQrToken { get; set; } = null!;

    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public int CheckInRadiusMeters { get; set; } = DefaultCheckInRadiusMeters;

    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Description { get; set; }

    /// <summary>True: a join with a gym or member code creates a Pending membership that staff approve.</summary>
    public bool JoinRequiresApproval { get; set; } = true;

    /// <summary>A member cancels a booking freely until this many hours before it starts (ER v4.2, default 12).</summary>
    public int BookingCancelWindowHours { get; set; } = DefaultBookingCancelWindowHours;

    /// <summary>Days a declined train-together request blocks a new one.</summary>
    public int DeclineWaitDays { get; set; } = DefaultDeclineWaitDays;

    /// <summary>Days after which an unanswered partner request expires.</summary>
    public int PartnerRequestExpiryDays { get; set; } = DefaultPartnerRequestExpiryDays;

    /// <summary>
    /// Most points a member can earn in one gym-local day (ER v4.2). Stored per gym but a constant in V1: always 300,
    /// no route changes it. Points returned from a cancelled shop reservation do not count toward it.
    /// </summary>
    public int DailyPointCap { get; set; } = DefaultDailyPointCap;

    /// <summary>
    /// The next shop reservation number of this gym (ER v4.2, default 1). Taken with one atomic UPDATE per
    /// reservation, so two members reserving at the same moment never get the same number.
    /// </summary>
    public int NextReservationNumber { get; set; } = 1;

    /// <summary>True: the gym is shown in the public directory (M1.21). Off by default; only the gym admin turns it on.</summary>
    public bool IsListed { get; set; }

    /// <summary>A city code of <see cref="DirectoryCatalog.Cities"/>, or null. Required to be listed.</summary>
    public string? City { get; set; }

    /// <summary>Free text within the city (a neighbourhood), or null.</summary>
    public string? Area { get; set; }

    /// <summary>True: <see cref="Phone"/> is part of the public profile. Off by default.</summary>
    public bool ShowPhone { get; set; }
}
