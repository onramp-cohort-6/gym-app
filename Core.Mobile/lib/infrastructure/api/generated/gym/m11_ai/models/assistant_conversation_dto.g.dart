// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'assistant_conversation_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

AssistantConversationDto _$AssistantConversationDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'title', 'status', 'escalation'],
    disallowNullValues: const ['id', 'title', 'status'],
  );
  return AssistantConversationDto(
    id: json['id'] as String,
    title: json['title'] as String,
    status: AssistantConversationDto._read_status(json['status']),
    escalation: json['escalation'] == null
        ? null
        : AssistantEscalationSummaryDto.fromJson(
            json['escalation'] as Map<String, dynamic>,
          ),
    additionalProperties:
        AssistantConversationDto._extras(json, 'additionalProperties') == null
        ? const {}
        : AssistantConversationDto._readExtras(
            AssistantConversationDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$AssistantConversationDtoToJson(
  AssistantConversationDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'title': instance.title,
  'status': ?AssistantConversationDto._write_status(instance.status),
  'escalation': instance.escalation?.toJson(),
};
