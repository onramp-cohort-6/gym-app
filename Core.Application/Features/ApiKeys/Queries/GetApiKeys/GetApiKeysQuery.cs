using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;

namespace Core.Application.Features.ApiKeys.Queries.GetApiKeys;

/// <summary>
/// Every key of the caller's session workspace, newest first, each Active, Expired or Revoked. Never contains a
/// key or hash. Platform admin or Admin-level member (<c>WorkspaceAdminGuard</c>); never an API-key caller.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.ApiKeys)]
public sealed record GetApiKeysQuery(int Page = 1, int PageSize = PageRequest.DefaultPageSize) : IQuery<PagedResponse<ApiKeySummaryResponse>>;
