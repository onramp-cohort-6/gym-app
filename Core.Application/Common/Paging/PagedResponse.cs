namespace Core.Application.Common.Paging;

/// <summary>
/// The one page envelope of the admin lists (workspaces, workspace members, roles, open invites, API keys): the
/// rows of the requested page plus enough to draw a pager. Same field names as the older per-feature envelopes
/// (<c>PagedUsersResponse</c> and friends), so a client reads every paged list the same way.
/// </summary>
public sealed record PagedResponse<T>(List<T> Items, int Page, int PageSize, int TotalCount, int TotalPages)
{
    /// <summary>Builds the envelope from one page of rows and the total number of rows behind it.</summary>
    public static PagedResponse<T> Create(List<T> items, PageRequest request, int totalCount) =>
        new(items, request.Page, request.PageSize, totalCount, (int)Math.Ceiling(totalCount / (double)request.PageSize));
}
