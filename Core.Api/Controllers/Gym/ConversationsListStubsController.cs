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
/// M8 chats list and unread badge (contract "M8 General channel and chats list", feature key <c>gym.chat</c>). Stubs.
/// The <c>/conversations/{id}</c> routes are real in <c>ConversationsController</c>.
/// </summary>
[ApiController]
[Route("api/v1/conversations")]
[Authorize]
[GymModule(GymModuleTag.M8)]
public sealed class ConversationsListStubsController : ControllerBase
{
    /// <summary>Cursor page of my conversations, General first then by last activity; filter by type. Any member.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<CursorPage<ConversationListItemDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<ConversationListItemDto>>> GetConversations(
        [FromQuery] ConversationType? type = null, [FromQuery] string? cursor = null, [FromQuery] int? take = null) =>
        this.StubOk(StubPaging.Cursor(ChatSamples.Conversations.Where(c => type is null || c.Type == type).ToList(), cursor, take));

    /// <summary>Unread messages over all my conversations, for the tab badge. Any member.</summary>
    [HttpGet("unread-count")]
    [Stub]
    [ProducesResponseType<BaseResponse<UnreadCountDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<UnreadCountDto>> GetUnreadCount() => this.StubOk(new UnreadCountDto(ChatSamples.UnreadTotal));
}
