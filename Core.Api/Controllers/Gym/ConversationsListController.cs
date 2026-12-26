using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Chat.Queries.GetConversations;
using Core.Application.Features.Chat.Queries.GetUnreadCount;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M8 chats list and unread badge (contract "M8 General channel and chats list", feature key <c>gym.chat</c>): any active member
/// of the session gym. The <c>/conversations/{id}</c> routes are in <c>ConversationsController</c>.
/// </summary>
[ApiController]
[Route("api/v1/conversations")]
[Authorize]
[GymModule(GymModuleTag.M8)]
public sealed class ConversationsListController(IMediator mediator) : ControllerBase
{
    /// <summary>Cursor page of my conversations: General first on the first page, then direct chats by last activity; filter by type.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<CursorPage<ConversationListItemDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConversations(
        [FromQuery] ConversationType? type = null, [FromQuery] string? cursor = null, [FromQuery] int? take = null,
        CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetConversationsQuery(type, cursor, take), cancellationToken));

    /// <summary>Unread messages over all my conversations for the tab badge (at most 99).</summary>
    [HttpGet("unread-count")]
    [ProducesResponseType<BaseResponse<UnreadCountDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetUnreadCountQuery(), cancellationToken));
}
