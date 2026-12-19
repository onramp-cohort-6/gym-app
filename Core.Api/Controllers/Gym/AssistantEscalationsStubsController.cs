using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Ai.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>
/// M11 staff escalations (contract "M11 Assistant and escalations"). Stubs. These need knowledge.manage, which does not exist yet
/// (#153), so they are plain [Authorize] for now.
/// </summary>
[ApiController]
[Route("api/v1/assistant/escalations")]
[Authorize]
[GymModule(GymModuleTag.M11)]
public sealed class AssistantEscalationsStubsController : ControllerBase
{
    /// <summary>Offset page of escalations, filter by status. Needs knowledge.manage (#153).</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<PagedResponse<EscalationRowDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<EscalationRowDto>>> GetEscalations(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] EscalationStatus? status = null) =>
        this.StubOk(StubPaging.Offset(AssistantSamples.Escalations.Where(e => status is null || e.Status == status)
            .Select(AssistantSamples.Row).ToList(), page, pageSize));

    /// <summary>One escalation with the AI draft reply and the conversation's recent messages. Needs knowledge.manage (#153).</summary>
    [HttpGet("{id:guid}")]
    [Stub]
    [StubErrors("Escalation.NotFound")]
    [ProducesResponseType<BaseResponse<EscalationDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<EscalationDto>> GetEscalation(Guid id) => this.StubOk(AssistantSamples.Escalation(id));

    /// <summary>Answer the member; the answer is added to the conversation and the member is notified. Needs knowledge.manage (#153).</summary>
    [HttpPost("{id:guid}/answer")]
    [Stub]
    [StubErrors("Escalation.NotFound", "Escalation.NotOpen")]
    [ProducesResponseType<BaseResponse<EscalationAnsweredDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<EscalationAnsweredDto>> Answer(Guid id, [FromBody] AnswerEscalationRequest request) =>
        this.StubOk(new EscalationAnsweredDto(id, EscalationStatus.Answered, Guid.Parse("6a1d0011-0003-4000-8000-0000000000ff")));

    /// <summary>Close an escalation without answering. Needs knowledge.manage (#153).</summary>
    [HttpPost("{id:guid}/close")]
    [Stub]
    [StubErrors("Escalation.NotFound", "Escalation.NotOpen")]
    [ProducesResponseType<BaseResponse<EscalationClosedDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<EscalationClosedDto>> Close(Guid id, [FromBody] CloseEscalationRequest request) =>
        this.StubOk(new EscalationClosedDto(id, EscalationStatus.Closed));
}
