// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'next_session_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

NextSessionDto _$NextSessionDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'startsAt',
      'localDate',
      'localStartTime',
      'spotsLeft',
    ],
    disallowNullValues: const ['id', 'startsAt', 'spotsLeft'],
  );
  return NextSessionDto(
    id: json['id'] as String,
    startsAt: json['startsAt'] as String,
    localDate: json['localDate'] as String?,
    localStartTime: json['localStartTime'] as String?,
    spotsLeft: NextSessionDto._read_spotsLeft(json['spotsLeft']),
    additionalProperties:
        NextSessionDto._extras(json, 'additionalProperties') == null
        ? const {}
        : NextSessionDto._readExtras(
            NextSessionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$NextSessionDtoToJson(NextSessionDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'startsAt': instance.startsAt,
      'localDate': instance.localDate,
      'localStartTime': instance.localStartTime,
      'spotsLeft': ?NextSessionDto._write_spotsLeft(instance.spotsLeft),
    };
