// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'message_moderation_result_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MessageModerationResultDto _$MessageModerationResultDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status'],
    disallowNullValues: const ['id', 'status'],
  );
  return MessageModerationResultDto(
    id: json['id'] as String,
    status: MessageModerationResultDto._read_status(json['status']),
    additionalProperties:
        MessageModerationResultDto._extras(json, 'additionalProperties') == null
        ? const {}
        : MessageModerationResultDto._readExtras(
            MessageModerationResultDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MessageModerationResultDtoToJson(
  MessageModerationResultDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'status': ?MessageModerationResultDto._write_status(instance.status),
};
