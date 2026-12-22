// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'assistant_message_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

AssistantMessageDto _$AssistantMessageDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'role',
      'content',
      'createdAt',
      'citations',
      'canEscalate',
    ],
    disallowNullValues: const [
      'id',
      'role',
      'content',
      'createdAt',
      'citations',
      'canEscalate',
    ],
  );
  return AssistantMessageDto(
    id: json['id'] as String,
    role: AssistantMessageDto._read_role(json['role']),
    content: json['content'] as String,
    createdAt: json['createdAt'] as String,
    citations: (json['citations'] as List<dynamic>)
        .map((e) => CitationDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    canEscalate: json['canEscalate'] as bool,
    additionalProperties:
        AssistantMessageDto._extras(json, 'additionalProperties') == null
        ? const {}
        : AssistantMessageDto._readExtras(
            AssistantMessageDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$AssistantMessageDtoToJson(
  AssistantMessageDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'role': ?AssistantMessageDto._write_role(instance.role),
  'content': instance.content,
  'createdAt': instance.createdAt,
  'citations': instance.citations.map((e) => e.toJson()).toList(),
  'canEscalate': instance.canEscalate,
};
