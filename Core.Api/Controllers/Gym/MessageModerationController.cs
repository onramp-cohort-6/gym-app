using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Chat.Commands.HideMessage;
using Core.Application.Features.Chat.Commands.RestoreMessage;
using Core.Application.Features.Chat.Contracts;
using Core.Domain.Identity;

namespace Core.Api.Controllers.Gym;

/// <summary>M8 staff moderation of General channel messages (feature <c>gym.chat</c>, permission <c>moderation.manage</c>).</summary>
[ApiController]
[Route("api/v1/moderation/messages")]
[Authorize(Policy = PermissionCatalog.Policies.ModerationManage)]
[GymModule(GymModuleTag.M8)]
public sealed class MessageModerationController(IMediator mediator) : ControllerBase
{
    /// <summary>Hide a General channel message ("removed by staff"); direct messages go through report cases. A deleted message stays Deleted.</summary>
    [HttpPost("{id:guid}/hide")]
    [ProducesResponseType<BaseResponse<MessageModerationResultDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Hide(Guid id, [FromBody] HideMessageRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new HideMessageCommand(id, request.Reason), cancellationToken));

    /// <summary>Show a hidden General channel message again. A deleted message stays Deleted.</summary>
    [HttpPost("{id:guid}/restore")]
    [ProducesResponseType<BaseResponse<MessageModerationResultDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Restore(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new RestoreMessageCommand(id), cancellationToken));
}
