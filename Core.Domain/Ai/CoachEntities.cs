using Core.Domain.Common;

namespace Core.Domain.Ai;

/// <summary>State of a coach plan. A plan is a draft until the member accepts or declines it.</summary>
public enum CoachPlanState
{
    Draft = 1,
    Accepted = 2,
    Declined = 3,
}

/// <summary>A week plan the AI coach made for a member from the gym's own classes and personal training.</summary>
public sealed class CoachPlan : AuditableEntity, IGymScoped
{
    public const int GoalMaxLength = 500;
    public const int SummaryMaxLength = 1000;

    public Guid WorkspaceId { get; set; }
    public Guid UserId { get; set; }
    public string Goal { get; set; } = null!;
    public string Summary { get; set; } = null!;
    public CoachPlanState Status { get; set; } = CoachPlanState.Draft;

    /// <summary>Langfuse trace.</summary>
    public string? TraceId { get; set; }
}

/// <summary>One suggested session of a plan. The booking request is created only after the member confirms (#233).</summary>
public sealed class CoachPlanItem : Entity, IGymScoped
{
    public const int NoteMaxLength = 300;

    public Guid WorkspaceId { get; set; }
    public Guid PlanId { get; set; }
    public int SortOrder { get; set; }

    /// <summary>Always one of this gym's services.</summary>
    public Guid? ServiceId { get; set; }

    public Guid? SessionId { get; set; }

    /// <summary>The request made for this item once the member confirmed the plan.</summary>
    public Guid? BookingId { get; set; }

    public string Note { get; set; } = null!;
}
