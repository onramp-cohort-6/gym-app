// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_assistant_reply_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfAssistantReplyDto _$BaseResponseOfAssistantReplyDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfAssistantReplyDto(
    payload: json['payload'] == null
        ? null
        : AssistantReplyDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfAssistantReplyDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfAssistantReplyDto._readExtras(
            BaseResponseOfAssistantReplyDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfAssistantReplyDtoToJson(
  BaseResponseOfAssistantReplyDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
