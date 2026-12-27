namespace Core.Application.Common.Paging;

/// <summary>
/// A normalised page request: <c>Page</c> is at least 1 and <c>PageSize</c> is between 1 and <see cref="MaxPageSize"/>
/// (a missing or non-positive value falls back to <see cref="DefaultPageSize"/>, an oversized one is clamped), so a
/// careless client can never make one request read a whole table.
/// </summary>
public readonly record struct PageRequest(int Page, int PageSize)
{
    /// <summary>Page size used when the caller sends none (or a non-positive one).</summary>
    public const int DefaultPageSize = 50;

    /// <summary>Largest page a caller can ask for.</summary>
    public const int MaxPageSize = 100;

    /// <summary>Rows to skip before this page.</summary>
    public int Skip => SkipFor(Page, PageSize);

    /// <summary>
    /// Rows to skip before a 1-based page. Computed in <see cref="long"/> and clamped, so a huge page number never
    /// overflows into a negative or an earlier offset: it just lands past the end.
    /// </summary>
    public static int SkipFor(int page, int pageSize) => (int)Math.Clamp((page - 1L) * pageSize, 0L, int.MaxValue);

    /// <summary>Normalises raw query-string values.</summary>
    public static PageRequest From(int page, int pageSize) =>
        new(page < 1 ? 1 : page, pageSize < 1 ? DefaultPageSize : pageSize > MaxPageSize ? MaxPageSize : pageSize);

    /// <summary>Trims a search term and turns blank into null.</summary>
    public static string? NormalizeSearch(string? search)
    {
        var trimmed = search?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed.Length > 100 ? trimmed[..100] : trimmed;
    }
}
