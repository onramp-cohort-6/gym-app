using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Paging;
using Core.Application.Features.Ai.Contracts;
using FluentValidation;
using MediatR;

namespace Core.Application.Features.Ai.Knowledge;

/// <summary><c>POST /knowledge/search</c>, the staff test search. The controller requires <c>knowledge.manage</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record SearchKnowledgeQuery(KnowledgeSearchRequest Search) : IQuery<ListResponse<KnowledgeSearchHitDto>>;

public sealed class SearchKnowledgeQueryValidator : AbstractValidator<SearchKnowledgeQuery>
{
    /// <summary>A question, not a document: bounds what one search can cost to embed.</summary>
    public const int QueryMaxLength = 2_000;

    public SearchKnowledgeQueryValidator()
    {
        RuleFor(x => x.Search.Query).NotEmpty().MaximumLength(QueryMaxLength);
    }
}

public sealed class SearchKnowledgeQueryHandler(
    ICallerContextService callerContextService,
    IKnowledgeSearch search)
    : IRequestHandler<SearchKnowledgeQuery, Result<ListResponse<KnowledgeSearchHitDto>>>
{
    public async Task<Result<ListResponse<KnowledgeSearchHitDto>>> Handle(
        SearchKnowledgeQuery request, CancellationToken cancellationToken)
    {
        // Resolving the caller sets the gym the search reads.
        var caller = await callerContextService.GetAsync(cancellationToken);
        if (!caller.IsSuccess)
            return Result<ListResponse<KnowledgeSearchHitDto>>.Failure(caller.Error);

        // The search keeps the number within 1 to 20.
        var matches = await search.SearchAsync(
            request.Search.Query, request.Search.Take ?? KnowledgeSearch.DefaultLimit, cancellationToken);
        if (!matches.IsSuccess)
            return Result<ListResponse<KnowledgeSearchHitDto>>.Failure(matches.Error);

        return Result<ListResponse<KnowledgeSearchHitDto>>.Success(new ListResponse<KnowledgeSearchHitDto>(
            matches.Value!.Select(m => new KnowledgeSearchHitDto(m.DocumentId, m.Title, m.ChunkIndex, m.Content, m.Score)).ToList()));
    }
}
