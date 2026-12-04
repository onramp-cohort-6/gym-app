namespace Core.Infrastructure.Persistence.Repositories;

/// <summary>Builds the pattern for a PostgreSQL <c>ILIKE</c> "contains" search from a user-typed term.</summary>
internal static class SearchPattern
{
    /// <summary>
    /// <c>%term%</c> with the LIKE wildcards (<c>%</c>, <c>_</c>) and the escape character (<c>\</c>) in the term
    /// escaped, so typing one of them searches for it literally instead of widening the match.
    /// </summary>
    public static string Contains(string term) =>
        "%" + term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
}
