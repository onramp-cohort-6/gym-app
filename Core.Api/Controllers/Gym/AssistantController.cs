using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Ai.Assistant;
using Core.Application.Features.Ai.Contracts;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M11 the member's assistant (contract "M11 Assistant and escalations", feature key <c>gym.ai.assistant</c>): conversations and
/// questions answered from the gym's knowledge base with citations. Own conversations only (another member's id is a 404).
/// Sending a question to staff is here too; the staff side is <see cref="AssistantEscalationsController"/>.
/// </summary>
[ApiController]
[Route("api/v1/assistant/conversations")]
[Authorize]
[GymModule(GymModuleTag.M11)]
public sealed class AssistantController(IMediator mediator) : ControllerBase
{
    /// <summary>Start a conversation. Any member.</summary>
    [HttpPost]
    [ProducesResponseType<BaseResponse<AssistantConversationCreatedDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CreateAssistantConversationCommand(), cancellationToken));

    /// <summary>Cursor page of my conversations, latest activity first.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<CursorPage<AssistantConversationRowDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConversations(
        [FromQuery] string? cursor = null, [FromQuery] int? take = null, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetAssistantConversationsQuery(cursor, take), cancellationToken));

    /// <summary>One of my conversations with its escalation, if any. 404 <c>Assistant.ConversationNotFound</c>.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<BaseResponse<AssistantConversationDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConversation(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetAssistantConversationQuery(id), cancellationToken));

    /// <summary>Cursor page of a conversation's messages, newest first, with citations and the low-confidence flag.</summary>
    [HttpGet("{id:guid}/messages")]
    [ProducesResponseType<BaseResponse<CursorPage<AssistantMessageDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMessages(
        Guid id, [FromQuery] string? cursor = null, [FromQuery] int? take = null, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetAssistantMessagesQuery(id, cursor, take), cancellationToken));

    /// <summary>
    /// Ask a question (up to 1000 characters); the answer comes back in the same response. 404 <c>Assistant.ConversationNotFound</c>,
    /// 429 <c>Assistant.RateLimited</c>, 503 <c>Assistant.Unavailable</c> (no model set up, or the provider is down).
    /// </summary>
    [HttpPost("{id:guid}/messages")]
    [ProducesResponseType<BaseResponse<AssistantReplyDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Send(Guid id, [FromBody] SendAssistantMessageRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new SendAssistantMessageCommand(id, request.Content), cancellationToken));

    /// <summary>
    /// Send one of my questions to staff. 404 <c>Assistant.ConversationNotFound</c>, 404 <c>Escalation.QuestionNotFound</c>,
    /// 409 <c>Escalation.AlreadyOpen</c>.
    /// </summary>
    [HttpPost("{id:guid}/escalations")]
    [ProducesResponseType<BaseResponse<EscalationCreatedDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Escalate(Guid id, [FromBody] CreateEscalationRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new EscalateAssistantQuestionCommand(id, request.MessageId), cancellationToken));
}
