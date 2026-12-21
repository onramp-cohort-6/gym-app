// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'save_double_points_window_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SaveDoublePointsWindowRequest _$SaveDoublePointsWindowRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['name', 'startsAt', 'endsAt', 'multiplier'],
    disallowNullValues: const ['name', 'startsAt', 'endsAt', 'multiplier'],
  );
  return SaveDoublePointsWindowRequest(
    name: json['name'] as String,
    startsAt: json['startsAt'] as String,
    endsAt: json['endsAt'] as String,
    multiplier: SaveDoublePointsWindowRequest._read_multiplier(
      json['multiplier'],
    ),
    additionalProperties:
        SaveDoublePointsWindowRequest._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : SaveDoublePointsWindowRequest._readExtras(
            SaveDoublePointsWindowRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SaveDoublePointsWindowRequestToJson(
  SaveDoublePointsWindowRequest instance,
) => <String, dynamic>{
  'name': instance.name,
  'startsAt': instance.startsAt,
  'endsAt': instance.endsAt,
  'multiplier': ?SaveDoublePointsWindowRequest._write_multiplier(
    instance.multiplier,
  ),
};
