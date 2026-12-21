// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'knowledge_search_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

KnowledgeSearchRequest _$KnowledgeSearchRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['query', 'take'],
    disallowNullValues: const ['query'],
  );
  return KnowledgeSearchRequest(
    query: json['query'] as String,
    take: KnowledgeSearchRequest._read_take(json['take']),
    additionalProperties:
        KnowledgeSearchRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : KnowledgeSearchRequest._readExtras(
            KnowledgeSearchRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$KnowledgeSearchRequestToJson(
  KnowledgeSearchRequest instance,
) => <String, dynamic>{
  'query': instance.query,
  'take': KnowledgeSearchRequest._write_take(instance.take),
};
