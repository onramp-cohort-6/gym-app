// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_knowledge_document_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfKnowledgeDocumentDto _$BaseResponseOfKnowledgeDocumentDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfKnowledgeDocumentDto(
    payload: json['payload'] == null
        ? null
        : KnowledgeDocumentDto.fromJson(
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
        BaseResponseOfKnowledgeDocumentDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfKnowledgeDocumentDto._readExtras(
            BaseResponseOfKnowledgeDocumentDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfKnowledgeDocumentDtoToJson(
  BaseResponseOfKnowledgeDocumentDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
