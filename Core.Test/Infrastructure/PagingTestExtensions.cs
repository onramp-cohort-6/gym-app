using MediatR;
using Core.Application.Common;
using Core.Application.Common.Paging;

namespace Core.Test.Infrastructure;

/// <summary>Helpers for tests that need every row of a paged admin list (the shared test database accumulates rows).</summary>
public static class PagingTestExtensions
{
    /// <summary>
    /// Reads every page of a paged list (largest page size) and returns all rows, failing the test when a page fails.
    /// <paramref name="request"/> builds the query for a 1-based page number.
    /// </summary>
    public static async Task<List<T>> AllAsync<T>(this ISender sender, Func<int, IRequest<Result<PagedResponse<T>>>> request)
    {
        var all = new List<T>();
        for (var page = 1; ; page++)
        {
            var result = await sender.Send(request(page));
            if (!result.IsSuccess)
                throw new Xunit.Sdk.XunitException($"Page {page} failed: {result.Error?.Code} {result.Error?.Message}");

            all.AddRange(result.Value!.Items);
            if (page >= result.Value.TotalPages)
                return all;
        }
    }
}
