namespace Core.Infrastructure.Services;

/// <summary>Bound from the <c>Retention</c> section (env: <c>Retention__ActivityLogDays</c>, ...). 0 keeps that data forever.</summary>
public sealed class RetentionOptions
{
    public const string SectionName = "Retention";

    /// <summary>Audit rows older than this are deleted. Default one year.</summary>
    public int ActivityLogDays { get; set; } = 365;

    /// <summary>Notifications (and their per-user rows) older than this are deleted. Default 180 days.</summary>
    public int NotificationDays { get; set; } = 180;

    /// <summary>Rows deleted per statement, so a large backlog never holds one long lock. Default 5000.</summary>
    public int BatchSize { get; set; } = 5000;
}
