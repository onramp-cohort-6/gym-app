namespace Core.Application.Common.Interfaces;

/// <summary>
/// The time zone of a gym (<c>Workspace.TimeZone</c>) as a <see cref="TimeZoneInfo"/>, for the gym-local rules in
/// <c>GymTime</c>. Takes the workspace id explicitly because background jobs (streaks, Comeback, reminders) work for
/// several gyms, not just the session gym. The answer is remembered for the lifetime of the scope.
/// </summary>
public interface IGymTimeZoneProvider
{
    /// <summary>
    /// The gym's zone. 404 <c>Gym.NotFound</c> for an unknown id, 422 <c>Gym.TimeZoneRequired</c> when none is set and
    /// 422 <c>Gym.TimeZoneInvalid</c> when the stored id is not a known IANA zone.
    /// </summary>
    Task<Result<TimeZoneInfo>> GetAsync(Guid workspaceId, CancellationToken cancellationToken = default);
}
