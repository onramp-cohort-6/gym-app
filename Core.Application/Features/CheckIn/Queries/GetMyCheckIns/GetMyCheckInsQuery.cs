using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.CheckIn.Contracts;

namespace Core.Application.Features.CheckIn.Queries.GetMyCheckIns;

/// <summary>
/// A cursor page of the caller's accepted check-ins in the session gym, newest first (<c>GET /me/check-ins</c>).
/// A cursor that was not issued by this route is 422 <c>Cursor.Invalid</c>.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record GetMyCheckInsQuery(string? Cursor, int? Take) : IQuery<CursorPage<MyCheckInDto>>;
