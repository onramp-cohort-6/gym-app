// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_assistant_conversation_created_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfAssistantConversationCreatedDto
_$BaseResponseOfAssistantConversationCreatedDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfAssistantConversationCreatedDto(
    payload: json['payload'] == null
        ? null
        : AssistantConversationCreatedDto.fromJson(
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
        BaseResponseOfAssistantConversationCreatedDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfAssistantConversationCreatedDto._readExtras(
            BaseResponseOfAssistantConversationCreatedDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfAssistantConversationCreatedDtoToJson(
  BaseResponseOfAssistantConversationCreatedDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
