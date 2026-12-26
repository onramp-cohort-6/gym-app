// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_list_response_of_knowledge_search_hit_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfListResponseOfKnowledgeSearchHitDto
_$BaseResponseOfListResponseOfKnowledgeSearchHitDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfListResponseOfKnowledgeSearchHitDto(
    payload: json['payload'] == null
        ? null
        : ListResponseOfKnowledgeSearchHitDto.fromJson(
            json['payload'] as Map<String, dynamic>,
          ),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfListResponseOfKnowledgeSearchHitDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfListResponseOfKnowledgeSearchHitDto._readExtras(
            BaseResponseOfListResponseOfKnowledgeSearchHitDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfListResponseOfKnowledgeSearchHitDtoToJson(
  BaseResponseOfListResponseOfKnowledgeSearchHitDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
