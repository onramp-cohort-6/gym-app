// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'knowledge_reindex_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

KnowledgeReindexDto _$KnowledgeReindexDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status'],
    disallowNullValues: const ['id', 'status'],
  );
  return KnowledgeReindexDto(
    id: json['id'] as String,
    status: KnowledgeReindexDto._read_status(json['status']),
    additionalProperties:
        KnowledgeReindexDto._extras(json, 'additionalProperties') == null
        ? const {}
        : KnowledgeReindexDto._readExtras(
            KnowledgeReindexDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$KnowledgeReindexDtoToJson(
  KnowledgeReindexDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'status': ?KnowledgeReindexDto._write_status(instance.status),
};
