// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'send_assistant_message_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SendAssistantMessageRequest _$SendAssistantMessageRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['content'],
    disallowNullValues: const ['content'],
  );
  return SendAssistantMessageRequest(
    content: json['content'] as String,
    additionalProperties:
        SendAssistantMessageRequest._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : SendAssistantMessageRequest._readExtras(
            SendAssistantMessageRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SendAssistantMessageRequestToJson(
  SendAssistantMessageRequest instance,
) => <String, dynamic>{'content': instance.content};
