using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M8 staff moderation of General channel messages (contract "M8 General channel and chats list"). Stubs; moderation.manage.</summary>
[ApiController]
[Route("api/v1/moderation/messages")]
[Authorize(Policy = PermissionCatalog.Policies.ModerationManage)]
[GymModule(GymModuleTag.M8)]
public sealed class MessageModerationStubsController : ControllerBase
{
    /// <summary>Hide a General channel message ("removed by staff"); direct messages go through report cases.</summary>
    [HttpPost("{id:guid}/hide")]
    [Stub]
    [StubErrors("Message.NotFound", "Message.NotModeratable")]
    [ProducesResponseType<BaseResponse<MessageModerationResultDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<MessageModerationResultDto>> Hide(Guid id, [FromBody] HideMessageRequest request) =>
        this.StubOk(new MessageModerationResultDto(id, MessageStatus.Hidden));

    /// <summary>Show a hidden General channel message again.</summary>
    [HttpPost("{id:guid}/restore")]
    [Stub]
    [StubErrors("Message.NotFound")]
    [ProducesResponseType<BaseResponse<MessageModerationResultDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<MessageModerationResultDto>> Restore(Guid id) =>
        this.StubOk(new MessageModerationResultDto(id, MessageStatus.Sent));
}
