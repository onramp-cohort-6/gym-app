// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'knowledge_search_hit_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

KnowledgeSearchHitDto _$KnowledgeSearchHitDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'documentId',
      'documentTitle',
      'chunkIndex',
      'content',
      'score',
    ],
    disallowNullValues: const [
      'documentId',
      'documentTitle',
      'chunkIndex',
      'content',
      'score',
    ],
  );
  return KnowledgeSearchHitDto(
    documentId: json['documentId'] as String,
    documentTitle: json['documentTitle'] as String,
    chunkIndex: KnowledgeSearchHitDto._read_chunkIndex(json['chunkIndex']),
    content: json['content'] as String,
    score: json['score'] as num,
    additionalProperties:
        KnowledgeSearchHitDto._extras(json, 'additionalProperties') == null
        ? const {}
        : KnowledgeSearchHitDto._readExtras(
            KnowledgeSearchHitDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$KnowledgeSearchHitDtoToJson(
  KnowledgeSearchHitDto instance,
) => <String, dynamic>{
  'documentId': instance.documentId,
  'documentTitle': instance.documentTitle,
  'chunkIndex': ?KnowledgeSearchHitDto._write_chunkIndex(instance.chunkIndex),
  'content': instance.content,
  'score': instance.score,
};
