namespace Core.Application.Common.Paging;

/// <summary>
/// A whole, unpaged list in an object (docs/gym/api-contract.md, responses written <c>items[]: …</c>), so a list
/// response can gain fields later without breaking clients.
/// </summary>
public sealed record ListResponse<T>(IReadOnlyList<T> Items);
