// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'moderation_result_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ModerationResultDto _$ModerationResultDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status'],
    disallowNullValues: const ['id', 'status'],
  );
  return ModerationResultDto(
    id: json['id'] as String,
    status: ModerationResultDto._read_status(json['status']),
    additionalProperties:
        ModerationResultDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ModerationResultDto._readExtras(
            ModerationResultDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ModerationResultDtoToJson(
  ModerationResultDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'status': ?ModerationResultDto._write_status(instance.status),
};
