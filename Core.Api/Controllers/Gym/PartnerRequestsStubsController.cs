using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M8 train-together requests (contract "M8 Train together"). Stubs; receiver and sender rules are checked by the handler.</summary>
[ApiController]
[Route("api/v1/partner-requests")]
[Authorize]
[GymModule(GymModuleTag.M8)]
public sealed class PartnerRequestsStubsController : ControllerBase
{
    /// <summary>Ask a member to train together, with a suggested time (empty means my own times) and a message. Any member.</summary>
    [HttpPost]
    [Stub]
    [StubErrors("Member.NotFound", "Partner.RequestPending", "Partner.DeclineWaitActive", "Partner.AlreadyPartners", "Partner.NotLooking",
        "Partner.SelfRequest")]
    [ProducesResponseType<BaseResponse<PartnerRequestCreatedDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PartnerRequestCreatedDto>> Create([FromBody] CreatePartnerRequest request) =>
        this.StubOk(new PartnerRequestCreatedDto(Guid.Parse("6a1d0008-0003-4000-8000-0000000000ff"), PartnerRequestStatus.Pending,
            GymSamples.Now.AddDays(7)));

    /// <summary>Cursor page of my incoming or outgoing requests. Any member.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<CursorPage<PartnerRequestDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<PartnerRequestDto>>> Get(
        [FromQuery] PartnerRequestDirection direction = PartnerRequestDirection.Incoming, [FromQuery] string? cursor = null,
        [FromQuery] int? take = null) =>
        this.StubOk(StubPaging.Cursor(direction == PartnerRequestDirection.Incoming ? TrainTogetherSamples.Incoming : TrainTogetherSamples.Outgoing,
            cursor, take));

    /// <summary>Accept a request; creates the partnership and its chat. Receiver only.</summary>
    [HttpPost("{id:guid}/accept")]
    [Stub]
    [StubErrors("Partner.RequestNotFound", "Partner.RequestNotPending")]
    [ProducesResponseType<BaseResponse<PartnerRequestAcceptedDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PartnerRequestAcceptedDto>> Accept(Guid id) =>
        this.StubOk(new PartnerRequestAcceptedDto(Guid.Parse("6a1d0008-0004-4000-8000-0000000000ff"), Guid.Parse("6a1d0008-0001-4000-8000-0000000000ff")));

    /// <summary>Decline a request; the sender waits DeclineWaitDays before asking again. Receiver only.</summary>
    [HttpPost("{id:guid}/decline")]
    [Stub]
    [StubErrors("Partner.RequestNotFound", "Partner.RequestNotPending")]
    [ProducesResponseType<BaseResponse<PartnerRequestStateDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PartnerRequestStateDto>> Decline(Guid id) => this.StubOk(new PartnerRequestStateDto(id, PartnerRequestStatus.Declined));

    /// <summary>Withdraw my request. Sender only.</summary>
    [HttpPost("{id:guid}/cancel")]
    [Stub]
    [StubErrors("Partner.RequestNotFound", "Partner.RequestNotPending")]
    [ProducesResponseType<BaseResponse<PartnerRequestStateDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PartnerRequestStateDto>> Cancel(Guid id) => this.StubOk(new PartnerRequestStateDto(id, PartnerRequestStatus.Cancelled));
}
