// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'double_points_window_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

DoublePointsWindowDto _$DoublePointsWindowDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'name', 'startsAt', 'endsAt', 'multiplier'],
    disallowNullValues: const [
      'id',
      'name',
      'startsAt',
      'endsAt',
      'multiplier',
    ],
  );
  return DoublePointsWindowDto(
    id: json['id'] as String,
    name: json['name'] as String,
    startsAt: json['startsAt'] as String,
    endsAt: json['endsAt'] as String,
    multiplier: DoublePointsWindowDto._read_multiplier(json['multiplier']),
    additionalProperties:
        DoublePointsWindowDto._extras(json, 'additionalProperties') == null
        ? const {}
        : DoublePointsWindowDto._readExtras(
            DoublePointsWindowDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$DoublePointsWindowDtoToJson(
  DoublePointsWindowDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'name': instance.name,
  'startsAt': instance.startsAt,
  'endsAt': instance.endsAt,
  'multiplier': ?DoublePointsWindowDto._write_multiplier(instance.multiplier),
};
