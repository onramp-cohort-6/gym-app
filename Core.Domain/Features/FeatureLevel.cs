namespace Core.Domain.Features;

/// <summary>The three places a feature switch can be set. A feature works for a user only when
/// it is on at every level (see <c>FeatureResolver</c>).</summary>
public enum FeatureLevel
{
    /// <summary>Set by the platform admin. Scope: <see cref="Guid.Empty"/>.</summary>
    Platform = 0,

    /// <summary>Set by the platform admin. Scope: the workspace id.</summary>
    Organisation = 1,

    /// <summary>Set by an organisation admin. Scope: the membership id (one user in one organisation).</summary>
    Membership = 2
}
