using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Commands.AddCoachTimeOff;
using Core.Application.Features.Booking.Commands.RemoveCoachTimeOff;
using Core.Application.Features.Booking.Commands.ReplaceCoachAvailability;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Booking.Queries.GetCoachAvailability;
using Core.Application.Features.Booking.Queries.GetCoaches;
using Core.Application.Features.Gyms.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M3 coaches, their weekly hours and time off (contract "M3 Services and booking"). The "Who" cells combine
/// permissions (services.manage or availability.manage, own hours), so these are plain [Authorize] and the handler checks.
/// </summary>
[ApiController]
[Route("api/v1/coaches")]
[Authorize]
[GymModule(GymModuleTag.M3)]
public sealed class CoachesController(IMediator mediator) : ControllerBase
{
    /// <summary>Coaches of the gym. Needs services.manage or availability.manage (checked by the handler).</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<ListResponse<MemberRef>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCoaches(CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetCoachesQuery(), cancellationToken));

    /// <summary>A coach's weekly hours and time off. availability.manage for own hours, else services.manage (checked by the handler).</summary>
    [HttpGet("{userId:guid}/availability")]
    [ProducesResponseType<BaseResponse<CoachAvailabilityDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAvailability(Guid userId, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetCoachAvailabilityQuery(userId), cancellationToken));

    /// <summary>Replace a coach's weekly hours. Same rule as reading them.</summary>
    [HttpPut("{userId:guid}/availability")]
    [ProducesResponseType<BaseResponse<WeeklyAvailabilityDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SetAvailability(
        Guid userId, [FromBody] WeeklyAvailabilityDto request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new ReplaceCoachAvailabilityCommand(userId, request.Weekly), cancellationToken));

    /// <summary>Add time off for a coach. Same rule as reading the hours.</summary>
    [HttpPost("{userId:guid}/time-off")]
    [ProducesResponseType<BaseResponse<TimeOffDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AddTimeOff(Guid userId, [FromBody] CreateTimeOffRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(
            new AddCoachTimeOffCommand(userId, request.StartsAt, request.EndsAt, request.Reason), cancellationToken));

    /// <summary>Remove a time-off entry. Same rule as reading the hours.</summary>
    [HttpDelete("{userId:guid}/time-off/{id:guid}")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveTimeOff(Guid userId, Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new RemoveCoachTimeOffCommand(userId, id), cancellationToken));
}
