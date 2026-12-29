using Core.Application.Common;

namespace Core.Application.Features.Ai.Knowledge;

internal static class KnowledgeErrors
{
    public static readonly Error NotFound = Error.NotFound("Knowledge.NotFound", "Knowledge document not found.");
}
