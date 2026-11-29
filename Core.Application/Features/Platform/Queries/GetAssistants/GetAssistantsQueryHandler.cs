using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Platform.Queries.GetAssistants;

public sealed class GetAssistantsQueryHandler(
    ICallerContextService callerContextService,
    IAssistantGrantRepository assistantGrantRepository) : IRequestHandler<GetAssistantsQuery, Result<IReadOnlyList<AssistantSummaryRow>>>
{
    public async Task<Result<IReadOnlyList<AssistantSummaryRow>>> Handle(GetAssistantsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<IReadOnlyList<AssistantSummaryRow>>.Failure(callerResult.Error);
        if (!callerResult.Value!.IsPlatformAdmin || callerResult.Value.IsSupportSession)
            return Result<IReadOnlyList<AssistantSummaryRow>>.Failure(Error.Forbidden(
                "Auth.Forbidden", "Only the platform admin can list support users."));

        return Result<IReadOnlyList<AssistantSummaryRow>>.Success(await assistantGrantRepository.ListAsync(200, cancellationToken));
    }
}
