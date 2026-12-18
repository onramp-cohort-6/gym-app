using Core.Application.Common.Paging;

namespace Core.Api.Stubs;

/// <summary>
/// Paging for stub samples. Offset pages clamp like the real lists (<see cref="PageRequest"/>). Cursor pages have two
/// pages: the first returns <see cref="NextCursor"/>, and a call with that cursor returns the rest with a null cursor.
/// </summary>
public static class StubPaging
{
    /// <summary>The fixed opaque cursor of the second (last) stub page.</summary>
    public const string NextCursor = "c2FtcGxlLXBhZ2UtMg";

    /// <summary>One offset page of <paramref name="items"/>.</summary>
    public static PagedResponse<T> Offset<T>(IReadOnlyList<T> items, int page, int pageSize)
    {
        var request = PageRequest.From(page, pageSize);
        return PagedResponse<T>.Create(items.Skip(request.Skip).Take(request.PageSize).ToList(), request, items.Count);
    }

    /// <summary>First page (about half of <paramref name="items"/>) without a cursor; the remainder with <see cref="NextCursor"/>.</summary>
    public static CursorPage<T> Cursor<T>(IReadOnlyList<T> items, string? cursor, int? take)
    {
        var size = CursorPage<T>.ClampTake(take);
        var firstCount = Math.Min(size, (items.Count + 1) / 2);
        if (cursor == NextCursor)
        {
            return new CursorPage<T>(items.Skip(firstCount).Take(size).ToList(), null);
        }

        return items.Count > firstCount
            ? new CursorPage<T>(items.Take(firstCount).ToList(), NextCursor)
            : new CursorPage<T>(items.ToList(), null);
    }
}
