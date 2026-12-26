// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_knowledge_reindex_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfKnowledgeReindexDto _$BaseResponseOfKnowledgeReindexDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfKnowledgeReindexDto(
    payload: json['payload'] == null
        ? null
        : KnowledgeReindexDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfKnowledgeReindexDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfKnowledgeReindexDto._readExtras(
            BaseResponseOfKnowledgeReindexDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfKnowledgeReindexDtoToJson(
  BaseResponseOfKnowledgeReindexDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
