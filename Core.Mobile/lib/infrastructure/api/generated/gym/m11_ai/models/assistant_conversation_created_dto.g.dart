// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'assistant_conversation_created_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

AssistantConversationCreatedDto _$AssistantConversationCreatedDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'title', 'status'],
    disallowNullValues: const ['id', 'title', 'status'],
  );
  return AssistantConversationCreatedDto(
    id: json['id'] as String,
    title: json['title'] as String,
    status: AssistantConversationCreatedDto._read_status(json['status']),
    additionalProperties:
        AssistantConversationCreatedDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : AssistantConversationCreatedDto._readExtras(
            AssistantConversationCreatedDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$AssistantConversationCreatedDtoToJson(
  AssistantConversationCreatedDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'title': instance.title,
  'status': ?AssistantConversationCreatedDto._write_status(instance.status),
};
