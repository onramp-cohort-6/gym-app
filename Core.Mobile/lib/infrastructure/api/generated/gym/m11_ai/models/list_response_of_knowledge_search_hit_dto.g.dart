// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_knowledge_search_hit_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfKnowledgeSearchHitDto
_$ListResponseOfKnowledgeSearchHitDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfKnowledgeSearchHitDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => KnowledgeSearchHitDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfKnowledgeSearchHitDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : ListResponseOfKnowledgeSearchHitDto._readExtras(
            ListResponseOfKnowledgeSearchHitDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfKnowledgeSearchHitDtoToJson(
  ListResponseOfKnowledgeSearchHitDto instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
