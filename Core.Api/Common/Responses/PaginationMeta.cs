namespace Core.Api.Common.Responses;

public sealed class PaginationMeta
{
    public int Page { get; init; }

    public int PageSize { get; init; }

    public long TotalCount { get; init; }

    public long TotalPages { get; init; }
}
