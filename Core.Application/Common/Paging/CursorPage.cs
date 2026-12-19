namespace Core.Application.Common.Paging;

/// <summary>
/// One page of a stream (feed, reels, comments, replies, standings, story viewers; docs/gym/api-contract.md,
/// "Cursor page"): query <c>?cursor=&amp;take=</c>. <see cref="NextCursor"/> is opaque and null on the last page.
/// </summary>
public sealed record CursorPage<T>(IReadOnlyList<T> Items, string? NextCursor)
{
    /// <summary>Page size used when the caller sends none (or a non-positive one).</summary>
    public const int DefaultTake = 20;

    /// <summary>Largest page a caller can ask for.</summary>
    public const int MaxTake = 50;

    /// <summary>Normalises a raw <c>take</c>: missing or non-positive becomes <see cref="DefaultTake"/>, too large is clamped.</summary>
    public static int ClampTake(int? take) =>
        take is null or < 1 ? DefaultTake : take > MaxTake ? MaxTake : take.Value;
}
