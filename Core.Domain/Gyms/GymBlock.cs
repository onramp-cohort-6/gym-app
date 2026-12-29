using Core.Domain.Common;

namespace Core.Domain.Gyms;

/// <summary>
/// A person this gym does not accept join requests or code joins from (M1.23-C). One row per gym and person. Staff only:
/// the person is never told.
/// </summary>
public sealed class GymBlock : IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid UserId { get; set; }

    /// <summary>Staff who blocked. No foreign key (history stays).</summary>
    public Guid BlockedByUserId { get; set; }

    public DateTimeOffset BlockedAt { get; set; }
}
