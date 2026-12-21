// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'week_bonus_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

WeekBonusDto _$WeekBonusDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['visits', 'points'],
    disallowNullValues: const ['visits', 'points'],
  );
  return WeekBonusDto(
    visits: WeekBonusDto._read_visits(json['visits']),
    points: WeekBonusDto._read_points(json['points']),
    additionalProperties:
        WeekBonusDto._extras(json, 'additionalProperties') == null
        ? const {}
        : WeekBonusDto._readExtras(
            WeekBonusDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$WeekBonusDtoToJson(WeekBonusDto instance) =>
    <String, dynamic>{
      'visits': ?WeekBonusDto._write_visits(instance.visits),
      'points': ?WeekBonusDto._write_points(instance.points),
    };
