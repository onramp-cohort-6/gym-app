using System.Text.Json.Serialization;

namespace Core.Application.Features.Ai.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<KnowledgeSourceType>))]
public enum KnowledgeSourceType { Upload, Text, Faq, Policy }

[JsonConverter(typeof(JsonStringEnumConverter<KnowledgeDocumentStatus>))]
public enum KnowledgeDocumentStatus { Draft, Indexing, Indexed, Failed }

public sealed record KnowledgeDocumentRowDto(Guid Id, string Title, KnowledgeSourceType SourceType, string Language, KnowledgeDocumentStatus Status, DateTimeOffset? IndexedAt);

public sealed record KnowledgeDocumentDto(
    Guid Id, string Title, KnowledgeSourceType SourceType, string Language, string? Content, Guid? MediaAssetId, KnowledgeDocumentStatus Status,
    DateTimeOffset? IndexedAt, int ChunkCount);

/// <summary>Text (title, content, language) or PDF (mediaAssetId).</summary>
public sealed record CreateKnowledgeDocumentRequest(string Title, KnowledgeSourceType SourceType, string Language, string? Content, Guid? MediaAssetId);

public sealed record UpdateKnowledgeDocumentRequest(string Title, KnowledgeSourceType SourceType, string Language, string? Content, Guid? MediaAssetId);

public sealed record KnowledgeReindexDto(Guid Id, KnowledgeDocumentStatus Status);

public sealed record KnowledgeSearchRequest(string Query, int? Take);

public sealed record KnowledgeSearchHitDto(Guid DocumentId, string DocumentTitle, int ChunkIndex, string Content, double Score);
