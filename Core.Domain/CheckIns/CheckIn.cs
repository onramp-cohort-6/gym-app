using Core.Domain.Common;

namespace Core.Domain.CheckIns;

/// <summary>Outcome of a check-in attempt (ER: <c>CheckIns.Status</c>).</summary>
public enum CheckInStatus
{
    Accepted = 1,
    Refused = 2,
}

/// <summary>Why an attempt was refused. Same names as the API error codes (ER v4.2).</summary>
public enum CheckInRefusalReason
{
    LocationDenied = 1,
    TooFar = 2,
    QrInvalid = 3,
    AlreadyToday = 4,
}

/// <summary>How the check-in was made (ER: <c>CheckIns.Method</c>).</summary>
public enum CheckInMethod
{
    Qr = 1,

    /// <summary>Entered by staff, with a reason.</summary>
    StaffCorrection = 2,
}

/// <summary>
/// One check-in attempt of a member at their gym. Only one <see cref="CheckInStatus.Accepted"/> row can exist per
/// member, gym and gym-local day; refused attempts are kept as history. An accepted check-in is also the proof of
/// attendance for a booking.
/// </summary>
public sealed class CheckIn : AuditableEntity, IGymScoped
{
    public const int CorrectionReasonMaxLength = 200;

    public Guid WorkspaceId { get; set; }
    public Guid UserId { get; set; }

    /// <summary>When the attempt was made (UTC).</summary>
    public DateTimeOffset CheckedInAt { get; set; }

    /// <summary>The gym-local calendar date of the attempt (from <c>Workspace.TimeZone</c>).</summary>
    public DateOnly LocalDate { get; set; }

    public CheckInStatus Status { get; set; } = CheckInStatus.Accepted;
    public CheckInRefusalReason? RefusalReason { get; set; }
    public CheckInMethod Method { get; set; } = CheckInMethod.Qr;

    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }

    /// <summary>Distance from the gym in metres, when the member sent a location.</summary>
    public int? DistanceMeters { get; set; }

    /// <summary>Staff member who entered the correction. Set only for <see cref="CheckInMethod.StaffCorrection"/>.</summary>
    public Guid? CorrectedByUserId { get; set; }

    public string? CorrectionReason { get; set; }
}
