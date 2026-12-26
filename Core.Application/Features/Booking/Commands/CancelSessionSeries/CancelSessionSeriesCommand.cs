using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.CancelSessionSeries;

/// <summary>Cancels every future session of a series and stops the job adding more (<c>POST /session-series/{id}/cancel</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record CancelSessionSeriesCommand(Guid Id, CancelSessionRequest Request) : ICommand<SeriesCancelledDto>;
