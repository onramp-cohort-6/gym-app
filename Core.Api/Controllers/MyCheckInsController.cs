using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.CheckIn.Contracts;
using Core.Application.Features.CheckIn.Queries.GetMyCheckIns;

namespace Core.Api.Controllers;

/// <summary>M4 the caller's check-in history (contract "M4 Check-in").</summary>
[ApiController]
[Route("api/v1/me/check-ins")]
[Authorize]
[GymModule(GymModuleTag.M4)]
public sealed class MyCheckInsController(IMediator mediator) : ControllerBase
{
    /// <summary>Cursor page of my check-ins, newest first, with the points each earned. Any member.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<CursorPage<MyCheckInDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyCheckIns([FromQuery] string? cursor = null, [FromQuery] int? take = null, CancellationToken cancellationToken = default)
        => this.ToActionResult(await mediator.Send(new GetMyCheckInsQuery(cursor, take), cancellationToken));
}
