using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Points.Contracts;

namespace Core.Application.Features.Points.Queries.GetMyPointTransactions;

/// <summary>
/// A cursor page of the caller's points movements in the session gym, newest first (<c>GET /me/points/transactions</c>).
/// <see cref="Direction"/> keeps only earned (plus) or spent (minus) rows. A cursor that was not issued by this route is 422 <c>Cursor.Invalid</c>.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record GetMyPointTransactionsQuery(PointDirection? Direction, string? Cursor, int? Take) : IQuery<CursorPage<PointTransactionDto>>;
