using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Commands.DeleteMessage;
using Core.Application.Features.Chat.Commands.MarkConversationRead;
using Core.Application.Features.Chat.Commands.SendMessage;
using Core.Application.Features.Chat.Commands.SetConversationMute;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Chat.Queries.GetConversation;
using Core.Application.Features.Chat.Queries.GetMessages;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M8 one conversation (contract "M8 Direct chat" with the General changes of "M8 General channel", feature key
/// <c>gym.chat</c>). Active members of the session gym only. Today it serves the General channel; a direct chat id answers
/// 404 until direct chats exist (#196). The chats list and unread count are the stubs of <c>ConversationsListStubsController</c>
/// (#193); the guid constraint keeps these routes apart from <c>unread-count</c>.
/// </summary>
[ApiController]
[Route("api/v1/conversations/{id:guid}")]
[Authorize]
[GymModule(GymModuleTag.M8)]
public sealed class ConversationsController(IMediator mediator) : ControllerBase
{
    /// <summary>One conversation: type, name (General), read-only and mute flags.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<ConversationDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetConversationQuery(id), cancellationToken));

    /// <summary>Cursor page of messages, newest first; deleted and hidden messages keep their place with an empty body.</summary>
    [HttpGet("messages")]
    [ProducesResponseType<BaseResponse<CursorPage<ChatMessageDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMessages(
        Guid id, [FromQuery] string? cursor = null, [FromQuery] int? take = null, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetMessagesQuery(id, cursor, take), cancellationToken));

    /// <summary>Send a message (up to 2000 characters); a story reply is for partners only and not allowed in General.</summary>
    [HttpPost("messages")]
    [ProducesResponseType<BaseResponse<ChatMessageDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Send(Guid id, [FromBody] SendMessageRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new SendMessageCommand(id, request), cancellationToken));

    /// <summary>Delete my own message (soft delete: it stays in place with an empty body). Sender only.</summary>
    [HttpDelete("messages/{messageId:guid}")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteMessage(Guid id, Guid messageId, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new DeleteMessageCommand(id, messageId), cancellationToken));

    /// <summary>Mark the conversation read up to now.</summary>
    [HttpPut("read")]
    [ProducesResponseType<BaseResponse<ReadReceiptDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new MarkConversationReadCommand(id), cancellationToken));

    /// <summary>Mute the conversation; idempotent.</summary>
    [HttpPut("mute")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Mute(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new SetConversationMuteCommand(id, true), cancellationToken));

    /// <summary>Unmute the conversation; idempotent.</summary>
    [HttpDelete("mute")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Unmute(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new SetConversationMuteCommand(id, false), cancellationToken));
}
