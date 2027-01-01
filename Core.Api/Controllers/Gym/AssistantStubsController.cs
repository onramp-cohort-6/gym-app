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
/// M11 the member's escalation of an assistant conversation (contract "M11 Assistant and escalations", feature key
/// <c>gym.ai.assistant</c>). Still a stub (#201); the conversation and message routes are in <see cref="AssistantController"/>.
/// </summary>
[ApiController]
[Route("api/v1/assistant/conversations")]
[Authorize]
[GymModule(GymModuleTag.M11)]
public sealed class AssistantStubsController : ControllerBase
{
    /// <summary>Send my question to staff.</summary>
    [HttpPost("{id:guid}/escalations")]
    [Stub]
    [StubErrors("Assistant.ConversationNotFound", "Escalation.AlreadyOpen")]
    [ProducesResponseType<BaseResponse<EscalationCreatedDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<EscalationCreatedDto>> Escalate(Guid id, [FromBody] CreateEscalationRequest request) =>
        this.StubOk(new EscalationCreatedDto(Guid.Parse("6a1d0011-0004-4000-8000-0000000000ff"), EscalationStatus.Open, EscalationReason.UserAsked,
            GymSamples.Now));
}
