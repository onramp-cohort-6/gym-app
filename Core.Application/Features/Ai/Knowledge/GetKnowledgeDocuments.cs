using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Paging;
using Core.Application.Features.Ai.Contracts;
using MediatR;

namespace Core.Application.Features.Ai.Knowledge;

/// <summary><c>GET /knowledge/documents</c>. The controller requires <c>knowledge.manage</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record GetKnowledgeDocumentsQuery(int Page, int PageSize, string? Search, KnowledgeDocumentStatus? Status)
    : IQuery<PagedResponse<KnowledgeDocumentRowDto>>;

public sealed class GetKnowledgeDocumentsQueryHandler(
    ICallerContextService callerContextService,
    IKnowledgeDocumentRepository repository)
    : IRequestHandler<GetKnowledgeDocumentsQuery, Result<PagedResponse<KnowledgeDocumentRowDto>>>
{
    public async Task<Result<PagedResponse<KnowledgeDocumentRowDto>>> Handle(
        GetKnowledgeDocumentsQuery request, CancellationToken cancellationToken)
    {
        // Resolving the caller sets the gym the repository reads.
        var caller = await callerContextService.GetAsync(cancellationToken);
        if (!caller.IsSuccess)
            return Result<PagedResponse<KnowledgeDocumentRowDto>>.Failure(caller.Error);

        var page = PageRequest.From(request.Page, request.PageSize);
        var (items, total) = await repository.ListAsync(
            page, PageRequest.NormalizeSearch(request.Search),
            request.Status is { } status ? KnowledgeMapping.ToDomain(status) : null, cancellationToken);

        return Result<PagedResponse<KnowledgeDocumentRowDto>>.Success(PagedResponse<KnowledgeDocumentRowDto>.Create(
            items.Select(KnowledgeMapping.ToRow).ToList(), page, total));
    }
}
