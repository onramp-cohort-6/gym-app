namespace Core.Domain.Changelog;

/// <summary>
/// Standard "Keep a Changelog" (keepachangelog.com) categories — the tag shown before each
/// entry's description, e.g. <c>[Fixed]</c>, <c>[Added]</c>.
/// </summary>
public enum ChangelogEntryType
{
    Added,
    Changed,
    Deprecated,
    Removed,
    Fixed,
    Security
}
