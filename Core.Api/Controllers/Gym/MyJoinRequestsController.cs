using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Commands.CancelJoinRequest;
using Core.Application.Features.Gyms.Commands.SendJoinRequest;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetMyJoinRequests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 the caller's own join requests (contract "M1 Gym discovery"). Any signed-in person.</summary>
[ApiController]
[Route("api/v1/me/join-requests")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class MyJoinRequestsController(IMediator mediator) : ControllerBase
{
    /// <summary>Ask a listed gym to let you join. Needs a verified email. Repeating it returns the waiting request.</summary>
    [HttpPost]
    [ProducesResponseType<BaseResponse<MyJoinRequestDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Send([FromBody] SendJoinRequestRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new SendJoinRequestCommand(request.GymId), cancellationToken));

    /// <summary>Your pending requests, from the directory and from a code, newest first.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<ListResponse<MyJoinRequestDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetMyJoinRequestsQuery(), cancellationToken));

    /// <summary>Cancel one of your pending requests.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CancelJoinRequestCommand(id), cancellationToken));
}
