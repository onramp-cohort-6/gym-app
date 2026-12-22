// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'knowledge_document_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

KnowledgeDocumentDto _$KnowledgeDocumentDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'title',
      'sourceType',
      'language',
      'content',
      'mediaAssetId',
      'status',
      'indexedAt',
      'chunkCount',
    ],
    disallowNullValues: const [
      'id',
      'title',
      'sourceType',
      'language',
      'status',
      'chunkCount',
    ],
  );
  return KnowledgeDocumentDto(
    id: json['id'] as String,
    title: json['title'] as String,
    sourceType: KnowledgeDocumentDto._read_sourceType(json['sourceType']),
    language: json['language'] as String,
    content: json['content'] as String?,
    mediaAssetId: json['mediaAssetId'] as String?,
    status: KnowledgeDocumentDto._read_status(json['status']),
    indexedAt: json['indexedAt'] as String?,
    chunkCount: KnowledgeDocumentDto._read_chunkCount(json['chunkCount']),
    additionalProperties:
        KnowledgeDocumentDto._extras(json, 'additionalProperties') == null
        ? const {}
        : KnowledgeDocumentDto._readExtras(
            KnowledgeDocumentDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$KnowledgeDocumentDtoToJson(
  KnowledgeDocumentDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'title': instance.title,
  'sourceType': ?KnowledgeDocumentDto._write_sourceType(instance.sourceType),
  'language': instance.language,
  'content': instance.content,
  'mediaAssetId': instance.mediaAssetId,
  'status': ?KnowledgeDocumentDto._write_status(instance.status),
  'indexedAt': instance.indexedAt,
  'chunkCount': ?KnowledgeDocumentDto._write_chunkCount(instance.chunkCount),
};
