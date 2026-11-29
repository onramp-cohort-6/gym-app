using Core.Domain.Common;

namespace Core.Domain.Changelog;

/// <summary>
/// One published version's worth of changelog entries — the "v1.3.10 · 20 Apr 2026" heading
/// grouping a list of <see cref="ChangelogEntry"/> rows underneath it.
/// </summary>
public sealed class ChangelogRelease : AuditableEntity
{
    /// <summary>Semver-style string, no leading "v" — the frontend prepends it, e.g. "1.3.10".</summary>
    public string Version { get; set; } = null!;

    public DateTimeOffset ReleasedAt { get; set; }

    public List<ChangelogEntry> Entries { get; set; } = [];
}
