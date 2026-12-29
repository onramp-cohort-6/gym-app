using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Ai.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>
/// The M11 knowledge routes still stubbed; the others are in <see cref="KnowledgeController"/>. Every route needs knowledge.manage.
/// </summary>
[ApiController]
[Route("api/v1/knowledge")]
[Authorize(Policy = PermissionCatalog.Policies.KnowledgeManage)]
[GymModule(GymModuleTag.M11)]
public sealed class KnowledgeStubsController : ControllerBase
{
    /// <summary>Update a document; re-indexes only when the content hash changes. Needs knowledge.manage.</summary>
    [HttpPut("documents/{id:guid}")]
    [Stub]
    [ProducesResponseType<BaseResponse<KnowledgeDocumentDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<KnowledgeDocumentDto>> Update(Guid id, [FromBody] UpdateKnowledgeDocumentRequest request) =>
        this.StubOk(Find(id) with
        {
            Title = request.Title, SourceType = request.SourceType, Language = request.Language, Content = request.Content,
            MediaAssetId = request.MediaAssetId, Status = KnowledgeDocumentStatus.Indexing,
        });

    /// <summary>Delete a document and its chunks. Needs knowledge.manage.</summary>
    [HttpDelete("documents/{id:guid}")]
    [Stub]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse> Delete(Guid id) => this.StubOk();

    /// <summary>Re-index a document; status goes to Indexing. The contract answers 202; the stub answers 200 like every stub. Needs knowledge.manage.</summary>
    [HttpPost("documents/{id:guid}/reindex")]
    [Stub]
    [ProducesResponseType<BaseResponse<KnowledgeReindexDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<KnowledgeReindexDto>> Reindex(Guid id) => this.StubOk(new KnowledgeReindexDto(id, KnowledgeDocumentStatus.Indexing));

    /// <summary>Test search: a query in, ranked chunks with scores out; this gym's chunks only. Needs knowledge.manage.</summary>
    [HttpPost("search")]
    [Stub]
    [ProducesResponseType<BaseResponse<ListResponse<KnowledgeSearchHitDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<KnowledgeSearchHitDto>>> Search([FromBody] KnowledgeSearchRequest request) =>
        this.StubOk(new ListResponse<KnowledgeSearchHitDto>(KnowledgeSamples.Hits.Take(Math.Clamp(request.Take ?? 5, 1, 20)).ToList()));

    private static KnowledgeDocumentDto Find(Guid id) =>
        KnowledgeSamples.Documents.FirstOrDefault(d => d.Id == id) ?? KnowledgeSamples.OpeningHours with { Id = id };
}
