// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'media_status_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MediaStatusDto _$MediaStatusDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'kind', 'status', 'failureReason', 'readyAt'],
    disallowNullValues: const ['id', 'kind', 'status'],
  );
  return MediaStatusDto(
    id: json['id'] as String,
    kind: MediaStatusDto._read_kind(json['kind']),
    status: MediaStatusDto._read_status(json['status']),
    failureReason: json['failureReason'] as String?,
    readyAt: json['readyAt'] as String?,
    additionalProperties:
        MediaStatusDto._extras(json, 'additionalProperties') == null
        ? const {}
        : MediaStatusDto._readExtras(
            MediaStatusDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MediaStatusDtoToJson(MediaStatusDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'kind': ?MediaStatusDto._write_kind(instance.kind),
      'status': ?MediaStatusDto._write_status(instance.status),
      'failureReason': instance.failureReason,
      'readyAt': instance.readyAt,
    };
