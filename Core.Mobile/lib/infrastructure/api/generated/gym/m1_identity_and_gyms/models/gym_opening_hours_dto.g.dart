// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'gym_opening_hours_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

GymOpeningHoursDto _$GymOpeningHoursDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['dayOfWeek', 'opensAt', 'closesAt'],
    disallowNullValues: const ['dayOfWeek', 'opensAt', 'closesAt'],
  );
  return GymOpeningHoursDto(
    dayOfWeek: GymOpeningHoursDto._read_dayOfWeek(json['dayOfWeek']),
    opensAt: json['opensAt'] as String,
    closesAt: json['closesAt'] as String,
    additionalProperties:
        GymOpeningHoursDto._extras(json, 'additionalProperties') == null
        ? const {}
        : GymOpeningHoursDto._readExtras(
            GymOpeningHoursDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$GymOpeningHoursDtoToJson(GymOpeningHoursDto instance) =>
    <String, dynamic>{
      'dayOfWeek': ?GymOpeningHoursDto._write_dayOfWeek(instance.dayOfWeek),
      'opensAt': instance.opensAt,
      'closesAt': instance.closesAt,
    };
