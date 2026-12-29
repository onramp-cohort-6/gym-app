using Core.Domain.Common;

namespace Core.Domain.Chat;

/// <summary>State of a train-together request (ER: <c>TrainTogetherRequests.Status</c>).</summary>
public enum TrainTogetherStatus
{
    Pending = 1,
    Accepted = 2,
    Declined = 3,
    Expired = 4,
    Cancelled = 5,
}

/// <summary>State of a partnership (ER: <c>Partnerships.Status</c>).</summary>
public enum PartnershipState
{
    Active = 1,
    Ended = 2,
}

/// <summary>One member asking another member of the same gym to train together.</summary>
public sealed class TrainTogetherRequest : AuditableEntity, IGymScoped
{
    public const int MessageMaxLength = 500;

    public Guid WorkspaceId { get; set; }
    public Guid RequesterUserId { get; set; }
    public Guid TargetUserId { get; set; }
    public string? Message { get; set; }

    /// <summary>One proposed date and time (UTC); null means the requester's own preferred times.</summary>
    public DateTimeOffset? SuggestedTime { get; set; }

    public TrainTogetherStatus Status { get; set; } = TrainTogetherStatus.Pending;

    /// <summary>Creation time plus the gym's request expiry days.</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>When the target answered (a decline wait counts from here).</summary>
    public DateTimeOffset? RespondedAt { get; set; }

    /// <summary>Still waiting for an answer and not past its expiry (no job has to have marked it Expired yet).</summary>
    public bool IsOpenAt(DateTimeOffset now) => Status == TrainTogetherStatus.Pending && ExpiresAt > now;
}

/// <summary>Two members who accepted to train together, with their chat. Either partner can end it alone.</summary>
public sealed class Partnership : AuditableEntity, IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid RequestId { get; set; }

    /// <summary>The smaller of the two user ids (<see cref="OrderedPair"/>), so a pair has one shape.</summary>
    public Guid UserAId { get; set; }
    public Guid UserBId { get; set; }
    public Guid ConversationId { get; set; }
    public PartnershipState Status { get; set; } = PartnershipState.Active;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public Guid? EndedByUserId { get; set; }

    /// <summary>
    /// Orders two ids the way PostgreSQL orders a <c>uuid</c> (by its text form), not the way <see cref="Guid.CompareTo(Guid)"/> does,
    /// so the table's <c>UserAId &lt; UserBId</c> check holds.
    /// </summary>
    public static (Guid A, Guid B) OrderedPair(Guid x, Guid y)
        => string.CompareOrdinal(x.ToString(), y.ToString()) <= 0 ? (x, y) : (y, x);
}
