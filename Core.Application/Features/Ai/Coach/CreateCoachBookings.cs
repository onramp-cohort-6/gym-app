using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Booking.Commands.CreateBooking;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Gyms.MyProfile;
using Core.Domain.Ai;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using DomainBookingStatus = Core.Domain.Bookings.BookingStatus;

namespace Core.Application.Features.Ai.Coach;

/// <summary><c>POST /coach/plans/{id}/bookings</c>: book the confirmed items of an accepted plan as the member.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiCoach)]
public sealed record CreateCoachBookingsCommand(Guid PlanId, CreateCoachBookingsRequest Request) : ICommand<CoachBookingsDto>;

public sealed class CreateCoachBookingsCommandValidator : AbstractValidator<CreateCoachBookingsCommand>
{
    /// <summary>A plan holds at most 7 items.</summary>
    public const int MaxItems = 7;

    public CreateCoachBookingsCommandValidator()
    {
        RuleFor(x => x.Request.ItemIds).NotNull().NotEmpty().Must(ids => ids.Count <= MaxItems)
            .WithMessage($"At most {MaxItems} items.");
    }
}

/// <summary>
/// The coach never books by itself: only after the member accepted the plan and named the items. Each item is booked by sending
/// the ordinary <see cref="CreateBookingCommand"/> as the caller, so it follows every rule of a normal booking (the service's
/// approval rule, places, the session not started, one open booking per session) and its own feature switch. The booking is
/// stored with source AiCoach. One item failing never stops the others; its error code is in its result. An item that already
/// has a request is answered with that request and is not booked twice.
/// </summary>
public sealed class CreateCoachBookingsCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    ICoachPlanRepository repository,
    IMediator mediator,
    ILogger<CreateCoachBookingsCommandHandler> logger)
    : IRequestHandler<CreateCoachBookingsCommand, Result<CoachBookingsDto>>
{
    public async Task<Result<CoachBookingsDto>> Handle(CreateCoachBookingsCommand request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<CoachBookingsDto>.Failure(access.Error);

        var plan = await repository.GetAsync(request.PlanId, access.Value!.UserId, cancellationToken);
        if (plan is null)
            return Result<CoachBookingsDto>.Failure(CoachErrors.PlanNotFound);
        if (plan.Status != CoachPlanState.Accepted)
            return Result<CoachBookingsDto>.Failure(CoachErrors.PlanNotAccepted);

        var items = plan.Items.ToDictionary(i => i.Id);
        var earlier = await repository.GetBookingStatusesAsync(
            plan.Items.Where(i => i.BookingId is not null).Select(i => i.BookingId!.Value).ToList(), cancellationToken);

        var results = new List<CoachBookingResultDto>();
        foreach (var itemId in request.Request.ItemIds.Distinct())
        {
            if (!items.TryGetValue(itemId, out var item) || item.SessionId is null)
            {
                results.Add(Failed(itemId, CoachErrors.ItemNotFound.Code));
                continue;
            }

            if (item.BookingId is { } existing)
            {
                var status = earlier.TryGetValue(existing, out var s) ? Enum.Parse<BookingStatus>(s.ToString()) : (BookingStatus?)null;
                results.Add(new CoachBookingResultDto(itemId, existing, status, null));
                continue;
            }

            var booked = await mediator.Send(
                new CreateBookingCommand(new CreateBookingRequest(item.SessionId.Value, null), FromCoach: true), cancellationToken);
            if (!booked.IsSuccess)
            {
                results.Add(Failed(itemId, booked.Error.Code));
                continue;
            }

            // The booking is saved already; a lost link only means a repeat answers Booking.AlreadyBooked for this item.
            if (!await repository.TrySetBookingAsync(itemId, booked.Value!.Id, cancellationToken))
                logger.LogWarning("Coach plan item {ItemId} already had a booking when {BookingId} was saved.", itemId, booked.Value.Id);
            results.Add(new CoachBookingResultDto(itemId, booked.Value.Id, booked.Value.Status, null));
        }

        return Result<CoachBookingsDto>.Success(new CoachBookingsDto(results));
    }

    private static CoachBookingResultDto Failed(Guid itemId, string code) => new(itemId, null, null, code);
}
