// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'knowledge_document_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

KnowledgeDocumentRowDto _$KnowledgeDocumentRowDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'title',
      'sourceType',
      'language',
      'status',
      'indexedAt',
    ],
    disallowNullValues: const [
      'id',
      'title',
      'sourceType',
      'language',
      'status',
    ],
  );
  return KnowledgeDocumentRowDto(
    id: json['id'] as String,
    title: json['title'] as String,
    sourceType: KnowledgeDocumentRowDto._read_sourceType(json['sourceType']),
    language: json['language'] as String,
    status: KnowledgeDocumentRowDto._read_status(json['status']),
    indexedAt: json['indexedAt'] as String?,
    additionalProperties:
        KnowledgeDocumentRowDto._extras(json, 'additionalProperties') == null
        ? const {}
        : KnowledgeDocumentRowDto._readExtras(
            KnowledgeDocumentRowDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$KnowledgeDocumentRowDtoToJson(
  KnowledgeDocumentRowDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'title': instance.title,
  'sourceType': ?KnowledgeDocumentRowDto._write_sourceType(instance.sourceType),
  'language': instance.language,
  'status': ?KnowledgeDocumentRowDto._write_status(instance.status),
  'indexedAt': instance.indexedAt,
};
