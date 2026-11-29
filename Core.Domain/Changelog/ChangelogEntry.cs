using Core.Domain.Common;

namespace Core.Domain.Changelog;

/// <summary>
/// One bullet point under a <see cref="ChangelogRelease"/>, e.g. "[Fixed] Dependency
/// vulnerabilities". <see cref="SortOrder"/> preserves the display order within its release
/// (insertion order, not creation timestamp — entries can be reordered independently later).
/// </summary>
public sealed class ChangelogEntry : Entity
{
    public Guid ChangelogReleaseId { get; set; }
    public ChangelogRelease ChangelogRelease { get; set; } = null!;

    public ChangelogEntryType Type { get; set; }
    public string Description { get; set; } = null!;
    public int SortOrder { get; set; }
}
