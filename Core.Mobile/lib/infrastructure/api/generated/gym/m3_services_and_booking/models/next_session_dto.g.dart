// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'next_session_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

NextSessionDto _$NextSessionDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'startsAt', 'spotsLeft'],
    disallowNullValues: const ['id', 'startsAt', 'spotsLeft'],
  );
  return NextSessionDto(
    id: json['id'] as String,
    startsAt: json['startsAt'] as String,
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
      'spotsLeft': ?NextSessionDto._write_spotsLeft(instance.spotsLeft),
    };
