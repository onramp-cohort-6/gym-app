// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'assistant_reply_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

AssistantReplyDto _$AssistantReplyDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['userMessageId', 'assistantMessage'],
    disallowNullValues: const ['userMessageId', 'assistantMessage'],
  );
  return AssistantReplyDto(
    userMessageId: json['userMessageId'] as String,
    assistantMessage: AssistantMessageDto.fromJson(
      json['assistantMessage'] as Map<String, dynamic>,
    ),
    additionalProperties:
        AssistantReplyDto._extras(json, 'additionalProperties') == null
        ? const {}
        : AssistantReplyDto._readExtras(
            AssistantReplyDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$AssistantReplyDtoToJson(AssistantReplyDto instance) =>
    <String, dynamic>{
      'userMessageId': instance.userMessageId,
      'assistantMessage': instance.assistantMessage.toJson(),
    };
