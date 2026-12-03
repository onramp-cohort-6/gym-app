using Core.Domain.Common;
using Core.Domain.Identity;

namespace Core.Domain.Webhooks;

/// <summary>
/// An HTTPS endpoint a workspace subscribed to platform events (Plan.md Phase 14). Managed by the
/// workspace's admins. The signing secret is never stored in plain text: <see cref="SecretEncrypted"/> is
/// the Data Protection ciphertext, the plain value is shown exactly once (at creation or rotation) and only a
/// short <see cref="SecretHint"/> is ever displayed again.
/// </summary>
public sealed class WebhookSubscription : AuditableEntity
{
    public Guid WorkspaceId { get; set; }
    public Workspace Workspace { get; set; } = null!;

    /// <summary>Human label shown in the UI ("Billing system"). Not unique.</summary>
    public string Name { get; set; } = null!;

    /// <summary>The target URL. Validated against private/loopback/link-local/metadata addresses when saved
    /// and again, after DNS resolution, on every delivery.</summary>
    public string Url { get; set; } = null!;

    /// <summary>Data Protection ciphertext of the HMAC signing secret.</summary>
    public string SecretEncrypted { get; set; } = null!;

    /// <summary>Display-only fragment of the secret ("whsec_ab…wxyz") so admins can tell secrets apart.</summary>
    public string SecretHint { get; set; } = null!;

    /// <summary>The event types (see the catalog in <c>WebhookEventCatalog</c>) this endpoint receives.</summary>
    public List<string> EventTypes { get; set; } = [];

    public bool IsEnabled { get; set; } = true;

    /// <summary>Dead-lettered deliveries in a row; reset by a successful delivery. Reaching the configured
    /// limit disables the endpoint (<see cref="DisabledReason"/>).</summary>
    public int ConsecutiveFailures { get; set; }

    /// <summary>Why the endpoint is disabled when the system (not an admin) disabled it; otherwise null.</summary>
    public string? DisabledReason { get; set; }

    public DateTimeOffset? LastDeliveryAt { get; set; }
    public DateTimeOffset? LastSuccessAt { get; set; }

    public List<WebhookDelivery> Deliveries { get; set; } = [];
}
