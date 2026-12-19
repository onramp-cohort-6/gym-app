using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Ai.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M11 the member's assistant conversations (contract "M11 Assistant and escalations", feature key <c>gym.ai.assistant</c>).
/// Stubs; every route is the caller's own conversations (checked by the handler).
/// </summary>
[ApiController]
[Route("api/v1/assistant/conversations")]
[Authorize]
[GymModule(GymModuleTag.M11)]
public sealed class AssistantStubsController : ControllerBase
{
    /// <summary>Start a conversation. Any member.</summary>
    [HttpPost]
    [Stub]
    [ProducesResponseType<BaseResponse<AssistantConversationCreatedDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<AssistantConversationCreatedDto>> Create() =>
        this.StubOk(new AssistantConversationCreatedDto(Guid.Parse("6a1d0011-0002-4000-8000-0000000000ff"), "New conversation",
            AssistantConversationStatus.Open));

    /// <summary>Cursor page of my conversations, latest first.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<CursorPage<AssistantConversationRowDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<AssistantConversationRowDto>>> GetConversations(
        [FromQuery] string? cursor = null, [FromQuery] int? take = null) =>
        this.StubOk(StubPaging.Cursor(AssistantSamples.Rows, cursor, take));

    /// <summary>One of my conversations with its escalation, if any.</summary>
    [HttpGet("{id:guid}")]
    [Stub]
    [StubErrors("Assistant.ConversationNotFound")]
    [ProducesResponseType<BaseResponse<AssistantConversationDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<AssistantConversationDto>> GetConversation(Guid id) => this.StubOk(AssistantSamples.Conversation(id));

    /// <summary>Cursor page of a conversation's messages, newest first, with citations and the low-confidence flag.</summary>
    [HttpGet("{id:guid}/messages")]
    [Stub]
    [StubErrors("Assistant.ConversationNotFound")]
    [ProducesResponseType<BaseResponse<CursorPage<AssistantMessageDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<AssistantMessageDto>>> GetMessages(
        Guid id, [FromQuery] string? cursor = null, [FromQuery] int? take = null) =>
        this.StubOk(StubPaging.Cursor([.. AssistantSamples.FreezeMessages.Reverse()], cursor, take));

    /// <summary>Ask a question (up to 1000 characters); the answer comes back in the same response.</summary>
    [HttpPost("{id:guid}/messages")]
    [Stub]
    [StubErrors("Assistant.ConversationNotFound", "Assistant.RateLimited", "Assistant.BudgetExceeded", "Assistant.Unavailable")]
    [ProducesResponseType<BaseResponse<AssistantReplyDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<AssistantReplyDto>> Send(Guid id, [FromBody] SendAssistantMessageRequest request) =>
        this.StubOk(new AssistantReplyDto(Guid.Parse("6a1d0011-0003-4000-8000-000000000098"), AssistantSamples.Answer(request.Content)));

    /// <summary>Send my question to staff.</summary>
    [HttpPost("{id:guid}/escalations")]
    [Stub]
    [StubErrors("Assistant.ConversationNotFound", "Escalation.AlreadyOpen")]
    [ProducesResponseType<BaseResponse<EscalationCreatedDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<EscalationCreatedDto>> Escalate(Guid id, [FromBody] CreateEscalationRequest request) =>
        this.StubOk(new EscalationCreatedDto(Guid.Parse("6a1d0011-0004-4000-8000-0000000000ff"), EscalationStatus.Open, EscalationReason.UserAsked,
            GymSamples.Now));
}
