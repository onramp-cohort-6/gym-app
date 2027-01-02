using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Ai.Assistant;
using Core.Application.Features.Ai.Contracts;
using Core.Domain.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>
/// M11 staff escalations (contract "M11 Assistant and escalations", feature key <c>gym.ai.assistant</c>): the questions the assistant
/// handed to staff, the AI draft reply, answering and closing. Every route needs knowledge.manage.
/// </summary>
[ApiController]
[Route("api/v1/assistant/escalations")]
[Authorize(Policy = PermissionCatalog.Policies.KnowledgeManage)]
[GymModule(GymModuleTag.M11)]
public sealed class AssistantEscalationsController(IMediator mediator) : ControllerBase
{
    /// <summary>Offset page of escalations (open ones first), filter by status. Needs knowledge.manage.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<PagedResponse<EscalationRowDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEscalations(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] EscalationStatus? status = null,
        CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetEscalationsQuery(page, pageSize, status), cancellationToken));

    /// <summary>One escalation with the AI draft reply and the conversation's recent messages. Needs knowledge.manage.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<BaseResponse<EscalationDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEscalation(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetEscalationQuery(id), cancellationToken));

    /// <summary>Answer the member; the answer is added to the conversation and the member is notified. Needs knowledge.manage.</summary>
    [HttpPost("{id:guid}/answer")]
    [ProducesResponseType<BaseResponse<EscalationAnsweredDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Answer(Guid id, [FromBody] AnswerEscalationRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new AnswerEscalationCommand(id, request.Content), cancellationToken));

    /// <summary>Close an escalation without answering. Needs knowledge.manage.</summary>
    [HttpPost("{id:guid}/close")]
    [ProducesResponseType<BaseResponse<EscalationClosedDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Close(Guid id, [FromBody] CloseEscalationRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CloseEscalationCommand(id, request.Reason), cancellationToken));
}
