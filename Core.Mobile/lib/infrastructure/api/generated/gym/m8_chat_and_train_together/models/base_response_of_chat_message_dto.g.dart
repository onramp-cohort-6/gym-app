// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_chat_message_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfChatMessageDto _$BaseResponseOfChatMessageDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfChatMessageDto(
    payload: json['payload'] == null
        ? null
        : ChatMessageDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfChatMessageDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfChatMessageDto._readExtras(
            BaseResponseOfChatMessageDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfChatMessageDtoToJson(
  BaseResponseOfChatMessageDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
