using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Permissions.Queries.GetMyPermissions;

public sealed record GetMyPermissionsQuery() : IQuery<List<string>>;
