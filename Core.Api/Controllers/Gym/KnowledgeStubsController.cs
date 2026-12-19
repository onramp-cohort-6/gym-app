using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Ai.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>
/// M11 knowledge base of the session gym (contract "M11 Knowledge base"). Stubs. Every route needs knowledge.manage,
/// which does not exist yet (#153): plain [Authorize] until then.
/// </summary>
[ApiController]
[Route("api/v1/knowledge")]
[Authorize]
[GymModule(GymModuleTag.M11)]
public sealed class KnowledgeStubsController : ControllerBase
{
    /// <summary>Documents, offset page: title, source type, language, status, indexed at. Needs knowledge.manage (#153, not yet in PermissionCatalog).</summary>
    [HttpGet("documents")]
    [Stub]
    [ProducesResponseType<BaseResponse<PagedResponse<KnowledgeDocumentRowDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<KnowledgeDocumentRowDto>>> GetDocuments(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? search = null, [FromQuery] KnowledgeDocumentStatus? status = null) =>
        this.StubOk(StubPaging.Offset(
            KnowledgeSamples.Documents.Where(d => (search is null || d.Title.Contains(search, StringComparison.OrdinalIgnoreCase)) && (status is null || d.Status == status))
                .Select(KnowledgeSamples.Row).ToList(), page, pageSize));

    /// <summary>Add a document: text (title, content, language) or PDF (mediaAssetId). Needs knowledge.manage (#153).</summary>
    [HttpPost("documents")]
    [Stub]
    [ProducesResponseType<BaseResponse<KnowledgeDocumentDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<KnowledgeDocumentDto>> Create([FromBody] CreateKnowledgeDocumentRequest request) =>
        this.StubOk(new KnowledgeDocumentDto(Guid.Parse("6a1d0011-0001-4000-8000-0000000000ff"), request.Title, request.SourceType, request.Language,
            request.Content, request.MediaAssetId, KnowledgeDocumentStatus.Indexing, null, 0));

    /// <summary>One document with its chunk count. Needs knowledge.manage (#153).</summary>
    [HttpGet("documents/{id:guid}")]
    [Stub]
    [ProducesResponseType<BaseResponse<KnowledgeDocumentDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<KnowledgeDocumentDto>> GetDocument(Guid id) => this.StubOk(Find(id));

    /// <summary>Update a document; re-indexes only when the content hash changes. Needs knowledge.manage (#153).</summary>
    [HttpPut("documents/{id:guid}")]
    [Stub]
    [ProducesResponseType<BaseResponse<KnowledgeDocumentDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<KnowledgeDocumentDto>> Update(Guid id, [FromBody] UpdateKnowledgeDocumentRequest request) =>
        this.StubOk(Find(id) with
        {
            Title = request.Title, SourceType = request.SourceType, Language = request.Language, Content = request.Content,
            MediaAssetId = request.MediaAssetId, Status = KnowledgeDocumentStatus.Indexing,
        });

    /// <summary>Delete a document and its chunks. Needs knowledge.manage (#153).</summary>
    [HttpDelete("documents/{id:guid}")]
    [Stub]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse> Delete(Guid id) => this.StubOk();

    /// <summary>Re-index a document; status goes to Indexing. The contract answers 202; the stub answers 200 like every stub. Needs knowledge.manage (#153).</summary>
    [HttpPost("documents/{id:guid}/reindex")]
    [Stub]
    [ProducesResponseType<BaseResponse<KnowledgeReindexDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<KnowledgeReindexDto>> Reindex(Guid id) => this.StubOk(new KnowledgeReindexDto(id, KnowledgeDocumentStatus.Indexing));

    /// <summary>Test search: a query in, ranked chunks with scores out; this gym's chunks only. Needs knowledge.manage (#153).</summary>
    [HttpPost("search")]
    [Stub]
    [ProducesResponseType<BaseResponse<ListResponse<KnowledgeSearchHitDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<KnowledgeSearchHitDto>>> Search([FromBody] KnowledgeSearchRequest request) =>
        this.StubOk(new ListResponse<KnowledgeSearchHitDto>(KnowledgeSamples.Hits.Take(Math.Clamp(request.Take ?? 5, 1, 20)).ToList()));

    private static KnowledgeDocumentDto Find(Guid id) =>
        KnowledgeSamples.Documents.FirstOrDefault(d => d.Id == id) ?? KnowledgeSamples.OpeningHours with { Id = id };
}
