using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Ai;

namespace Core.Application.Features.Ai.Knowledge;

internal static class KnowledgeMapping
{
    public static KnowledgeDocumentRowDto ToRow(KnowledgeDocument d) =>
        new(d.Id, d.Title, ToContract(d.SourceType), d.Language, ToContract(d.Status), d.IndexedAt);

    public static KnowledgeDocumentDto ToDto(KnowledgeDocument d, int chunkCount) =>
        new(d.Id, d.Title, ToContract(d.SourceType), d.Language, d.Content, d.MediaAssetId, ToContract(d.Status),
            d.IndexedAt, chunkCount);

    public static KnowledgeSource ToDomain(KnowledgeSourceType source) => source switch
    {
        KnowledgeSourceType.Text => KnowledgeSource.Text,
        KnowledgeSourceType.Faq => KnowledgeSource.Faq,
        KnowledgeSourceType.Policy => KnowledgeSource.Policy,
        _ => KnowledgeSource.Upload,
    };

    public static KnowledgeStatus ToDomain(KnowledgeDocumentStatus status) => status switch
    {
        KnowledgeDocumentStatus.Draft => KnowledgeStatus.Draft,
        KnowledgeDocumentStatus.Indexing => KnowledgeStatus.Indexing,
        KnowledgeDocumentStatus.Indexed => KnowledgeStatus.Indexed,
        _ => KnowledgeStatus.Failed,
    };

    private static KnowledgeSourceType ToContract(KnowledgeSource source) => source switch
    {
        KnowledgeSource.Text => KnowledgeSourceType.Text,
        KnowledgeSource.Faq => KnowledgeSourceType.Faq,
        KnowledgeSource.Policy => KnowledgeSourceType.Policy,
        _ => KnowledgeSourceType.Upload,
    };

    private static KnowledgeDocumentStatus ToContract(KnowledgeStatus status) => status switch
    {
        KnowledgeStatus.Draft => KnowledgeDocumentStatus.Draft,
        KnowledgeStatus.Indexing => KnowledgeDocumentStatus.Indexing,
        KnowledgeStatus.Indexed => KnowledgeDocumentStatus.Indexed,
        _ => KnowledgeDocumentStatus.Failed,
    };
}
