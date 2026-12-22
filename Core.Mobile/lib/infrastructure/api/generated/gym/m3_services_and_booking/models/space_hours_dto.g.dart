// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'space_hours_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SpaceHoursDto _$SpaceHoursDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['dayOfWeek', 'opensAt', 'closesAt'],
    disallowNullValues: const ['dayOfWeek', 'opensAt', 'closesAt'],
  );
  return SpaceHoursDto(
    dayOfWeek: SpaceHoursDto._read_dayOfWeek(json['dayOfWeek']),
    opensAt: json['opensAt'] as String,
    closesAt: json['closesAt'] as String,
    additionalProperties:
        SpaceHoursDto._extras(json, 'additionalProperties') == null
        ? const {}
        : SpaceHoursDto._readExtras(
            SpaceHoursDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SpaceHoursDtoToJson(SpaceHoursDto instance) =>
    <String, dynamic>{
      'dayOfWeek': ?SpaceHoursDto._write_dayOfWeek(instance.dayOfWeek),
      'opensAt': instance.opensAt,
      'closesAt': instance.closesAt,
    };
