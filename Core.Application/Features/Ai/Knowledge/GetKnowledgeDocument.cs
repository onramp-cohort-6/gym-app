using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Ai.Contracts;
using MediatR;

namespace Core.Application.Features.Ai.Knowledge;

/// <summary><c>GET /knowledge/documents/{id}</c>. The controller requires <c>knowledge.manage</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record GetKnowledgeDocumentQuery(Guid Id) : IQuery<KnowledgeDocumentDto>;

public sealed class GetKnowledgeDocumentQueryHandler(
    ICallerContextService callerContextService,
    IKnowledgeDocumentRepository repository)
    : IRequestHandler<GetKnowledgeDocumentQuery, Result<KnowledgeDocumentDto>>
{
    public async Task<Result<KnowledgeDocumentDto>> Handle(GetKnowledgeDocumentQuery request, CancellationToken cancellationToken)
    {
        var caller = await callerContextService.GetAsync(cancellationToken);
        if (!caller.IsSuccess)
            return Result<KnowledgeDocumentDto>.Failure(caller.Error);

        return await repository.GetAsync(request.Id, cancellationToken) is var (document, chunkCount)
            ? Result<KnowledgeDocumentDto>.Success(KnowledgeMapping.ToDto(document, chunkCount))
            : Result<KnowledgeDocumentDto>.Failure(Error.NotFound("Knowledge.NotFound", "Knowledge document not found."));
    }
}
