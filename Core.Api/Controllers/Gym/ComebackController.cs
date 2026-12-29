using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using PagedCases = Core.Application.Common.Paging.PagedResponse<Core.Application.Features.Comeback.Contracts.ComebackCaseDto>;
using Core.Application.Features.Comeback.Commands;
using Core.Application.Features.Comeback.Contracts;
using Core.Application.Features.Comeback.Queries;
using Core.Domain.Identity;

namespace Core.Api.Controllers.Gym;

/// <summary>M10 Comeback rules and cases (contract "M10 Comeback", feature key <c>gym.comeback</c>); notifications.manage.</summary>
[ApiController]
[Route("api/v1/comeback")]
[Authorize(Policy = PermissionCatalog.Policies.NotificationsManage)]
[GymModule(GymModuleTag.M10)]
public sealed class ComebackController(IMediator mediator) : ControllerBase
{
    /// <summary>Every Comeback rule of the gym.</summary>
    [HttpGet("rules")]
    [ProducesResponseType<BaseResponse<ListResponse<ComebackRuleDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRules(CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetComebackRulesQuery(), cancellationToken));

    /// <summary>Create a rule.</summary>
    [HttpPost("rules")]
    [ProducesResponseType<BaseResponse<ComebackRuleDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateRule([FromBody] SaveComebackRuleRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new SaveComebackRuleCommand(null, request), cancellationToken));

    /// <summary>Update a rule; it is switched off with isEnabled.</summary>
    [HttpPut("rules/{id:guid}")]
    [ProducesResponseType<BaseResponse<ComebackRuleDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateRule(Guid id, [FromBody] SaveComebackRuleRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new SaveComebackRuleCommand(id, request), cancellationToken));

    /// <summary>Offset page of detected members, newest first; filter by status and rule.</summary>
    [HttpGet("cases")]
    [ProducesResponseType<BaseResponse<PagedCases>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCases(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] ComebackCaseStatus? status = null, [FromQuery] Guid? ruleId = null,
        CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetComebackCasesQuery(page, pageSize, status, ruleId), cancellationToken));
}
