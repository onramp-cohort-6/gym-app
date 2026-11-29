using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;
using Core.Application.Features.Users.Queries.GetUsers;

namespace Core.Application.Features.Users.Queries.GetUserById;

[RequiresFeature(FeatureRegistry.Keys.Users)]
public sealed record GetUserByIdQuery(Guid UserId) : IQuery<UserResponse>;
