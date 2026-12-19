using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M3 weekly session series (contract "M3 Services and booking"). Stub; services.manage.</summary>
[ApiController]
[Route("api/v1/session-series")]
[Authorize(Policy = PermissionCatalog.Policies.ServicesManage)]
[GymModule(GymModuleTag.M3)]
public sealed class SessionSeriesStubsController : ControllerBase
{
    /// <summary>Cancel every future session of a series; optionally notify the booked members.</summary>
    [HttpPost("{id:guid}/cancel")]
    [Stub]
    [StubErrors("Series.NotFound")]
    [ProducesResponseType<BaseResponse<SeriesCancelledDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<SeriesCancelledDto>> Cancel(Guid id, [FromBody] CancelSessionRequest request) =>
        this.StubOk(new SeriesCancelledDto(id, 8));
}
