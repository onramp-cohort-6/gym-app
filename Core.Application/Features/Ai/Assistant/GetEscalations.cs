using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Paging;
using Core.Application.Features.Ai.Contracts;
using MediatR;

namespace Core.Application.Features.Ai.Assistant;

/// <summary><c>GET /assistant/escalations</c>. The controller requires <c>knowledge.manage</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record GetEscalationsQuery(int Page, int PageSize, EscalationStatus? Status) : IQuery<PagedResponse<EscalationRowDto>>;

public sealed class GetEscalationsQueryHandler(ICallerContextService callerContextService, IAssistantRepository repository)
    : IRequestHandler<GetEscalationsQuery, Result<PagedResponse<EscalationRowDto>>>
{
    public async Task<Result<PagedResponse<EscalationRowDto>>> Handle(GetEscalationsQuery request, CancellationToken cancellationToken)
    {
        // Resolving the caller sets the gym the repository reads.
        var caller = await callerContextService.GetAsync(cancellationToken);
        if (!caller.IsSuccess)
            return Result<PagedResponse<EscalationRowDto>>.Failure(caller.Error);

        var page = PageRequest.From(request.Page, request.PageSize);
        var (items, total) = await repository.ListEscalationsAsync(
            page, request.Status is { } status ? EscalationMapping.ToDomain(status) : null, cancellationToken);
        return Result<PagedResponse<EscalationRowDto>>.Success(
            PagedResponse<EscalationRowDto>.Create(items.Select(EscalationMapping.ToRow).ToList(), page, total));
    }
}
