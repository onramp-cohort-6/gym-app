// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'assistant_conversation_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

AssistantConversationRowDto _$AssistantConversationRowDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'title',
      'status',
      'updatedAt',
      'lastMessagePreview',
    ],
    disallowNullValues: const ['id', 'title', 'status', 'updatedAt'],
  );
  return AssistantConversationRowDto(
    id: json['id'] as String,
    title: json['title'] as String,
    status: AssistantConversationRowDto._read_status(json['status']),
    updatedAt: json['updatedAt'] as String,
    lastMessagePreview: json['lastMessagePreview'] as String?,
    additionalProperties:
        AssistantConversationRowDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : AssistantConversationRowDto._readExtras(
            AssistantConversationRowDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$AssistantConversationRowDtoToJson(
  AssistantConversationRowDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'title': instance.title,
  'status': ?AssistantConversationRowDto._write_status(instance.status),
  'updatedAt': instance.updatedAt,
  'lastMessagePreview': instance.lastMessagePreview,
};
