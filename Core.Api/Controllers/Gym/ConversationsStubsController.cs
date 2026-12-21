using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M8 one conversation, Direct or the General channel (contract "M8 Direct chat" with the General changes of "M8 General
/// channel", feature key <c>gym.chat</c>). Stubs; participants only (checked by the handler). The chats list and unread count
/// are in the P.6Y stubs; the guid constraint keeps these routes apart from <c>unread-count</c>.
/// </summary>
[ApiController]
[Route("api/v1/conversations/{id:guid}")]
[Authorize]
[GymModule(GymModuleTag.M8)]
public sealed class ConversationsStubsController : ControllerBase
{
    /// <summary>One conversation: type, name (General) or partner (Direct), read-only and mute flags, and the partner's last read time.</summary>
    [HttpGet]
    [Stub]
    [StubErrors("Conversation.NotFound")]
    [ProducesResponseType<BaseResponse<ConversationDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ConversationDto>> Get(Guid id) => this.StubOk(DirectChatSamples.Conversation(id));

    /// <summary>Cursor page of messages, newest first; deleted and hidden messages keep their place with an empty body.</summary>
    [HttpGet("messages")]
    [Stub]
    [StubErrors("Conversation.NotFound")]
    [ProducesResponseType<BaseResponse<CursorPage<ChatMessageDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<ChatMessageDto>>> GetMessages(Guid id, [FromQuery] string? cursor = null, [FromQuery] int? take = null) =>
        this.StubOk(StubPaging.Cursor(DirectChatSamples.MessagesOf(id), cursor, take));

    /// <summary>Send a message (up to 2000 characters); a story reply is for partners only and not allowed in General.</summary>
    [HttpPost("messages")]
    [Stub]
    [StubErrors("Conversation.NotFound", "Conversation.ReadOnly", "Message.StoryReplyNotAllowed")]
    [ProducesResponseType<BaseResponse<ChatMessageDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ChatMessageDto>> Send(Guid id, [FromBody] SendMessageRequest request) =>
        this.StubOk(new ChatMessageDto(Guid.Parse("6a1d0008-0002-4000-8000-0000000000ff"), GymSamples.Layla.UserId, GymSamples.Layla.DisplayName,
            GymSamples.Layla.AvatarUrl, request.Body, MessageStatus.Sent, GymSamples.Now,
            request.ReplyToStoryId is null ? null : new ReplyToStoryDto(request.ReplyToStoryId.Value, null, false)));

    /// <summary>Delete my own message (soft delete: it stays in place with an empty body). Sender only.</summary>
    [HttpDelete("messages/{messageId:guid}")]
    [Stub]
    [StubErrors("Message.NotFound")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse> DeleteMessage(Guid id, Guid messageId) => this.StubOk();

    /// <summary>Mark the conversation read up to now.</summary>
    [HttpPut("read")]
    [Stub]
    [StubErrors("Conversation.NotFound")]
    [ProducesResponseType<BaseResponse<ReadReceiptDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ReadReceiptDto>> MarkRead(Guid id) => this.StubOk(new ReadReceiptDto(GymSamples.Now));

    /// <summary>Mute the conversation; idempotent.</summary>
    [HttpPut("mute")]
    [Stub]
    [StubErrors("Conversation.NotFound")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse> Mute(Guid id) => this.StubOk();

    /// <summary>Unmute the conversation; idempotent.</summary>
    [HttpDelete("mute")]
    [Stub]
    [StubErrors("Conversation.NotFound")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse> Unmute(Guid id) => this.StubOk();
}
