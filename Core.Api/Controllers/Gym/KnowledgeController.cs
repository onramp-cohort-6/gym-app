using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Ai.Knowledge;
using Core.Domain.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M11 knowledge base of the session gym (contract "M11 Knowledge base"). Every route needs knowledge.manage.</summary>
[ApiController]
[Route("api/v1/knowledge")]
[Authorize(Policy = PermissionCatalog.Policies.KnowledgeManage)]
[GymModule(GymModuleTag.M11)]
public sealed class KnowledgeController(IMediator mediator) : ControllerBase
{
    /// <summary>Documents, offset page: title, source type, language, status, indexed at. Needs knowledge.manage.</summary>
    [HttpGet("documents")]
    [ProducesResponseType<BaseResponse<PagedResponse<KnowledgeDocumentRowDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDocuments(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? search = null,
        [FromQuery] KnowledgeDocumentStatus? status = null, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetKnowledgeDocumentsQuery(page, pageSize, search, status), cancellationToken));

    /// <summary>Add a text document (title, content, language); indexing starts at once. Needs knowledge.manage.</summary>
    [HttpPost("documents")]
    [ProducesResponseType<BaseResponse<KnowledgeDocumentDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create(
        [FromBody] CreateKnowledgeDocumentRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CreateKnowledgeDocumentCommand(request), cancellationToken));

    /// <summary>One document with its chunk count. Needs knowledge.manage.</summary>
    [HttpGet("documents/{id:guid}")]
    [ProducesResponseType<BaseResponse<KnowledgeDocumentDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDocument(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetKnowledgeDocumentQuery(id), cancellationToken));

    /// <summary>Update a text document; re-indexes only when the content hash changes. Needs knowledge.manage.</summary>
    [HttpPut("documents/{id:guid}")]
    [ProducesResponseType<BaseResponse<KnowledgeDocumentDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(
        Guid id, [FromBody] UpdateKnowledgeDocumentRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new UpdateKnowledgeDocumentCommand(id, request), cancellationToken));

    /// <summary>Delete a document and its chunks. Needs knowledge.manage.</summary>
    [HttpDelete("documents/{id:guid}")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new DeleteKnowledgeDocumentCommand(id), cancellationToken));

    /// <summary>Re-index a document; answers 202 and the status goes to Indexing. Needs knowledge.manage.</summary>
    [HttpPost("documents/{id:guid}/reindex")]
    [ProducesResponseType<BaseResponse<KnowledgeReindexDto>>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Reindex(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ReindexKnowledgeDocumentCommand(id), cancellationToken);
        var response = this.ToActionResult(result);
        if (result.IsSuccess)
            ((ObjectResult)response).StatusCode = StatusCodes.Status202Accepted;
        return response;
    }

    /// <summary>Test search: a query in, ranked chunks with scores out; this gym's chunks only. Needs knowledge.manage.</summary>
    [HttpPost("search")]
    [ProducesResponseType<BaseResponse<ListResponse<KnowledgeSearchHitDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromBody] KnowledgeSearchRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new SearchKnowledgeQuery(request), cancellationToken));
}
