// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'active_double_window_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ActiveDoubleWindowDto _$ActiveDoubleWindowDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['name', 'endsAt', 'multiplier'],
    disallowNullValues: const ['name', 'endsAt', 'multiplier'],
  );
  return ActiveDoubleWindowDto(
    name: json['name'] as String,
    endsAt: json['endsAt'] as String,
    multiplier: ActiveDoubleWindowDto._read_multiplier(json['multiplier']),
    additionalProperties:
        ActiveDoubleWindowDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ActiveDoubleWindowDto._readExtras(
            ActiveDoubleWindowDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ActiveDoubleWindowDtoToJson(
  ActiveDoubleWindowDto instance,
) => <String, dynamic>{
  'name': instance.name,
  'endsAt': instance.endsAt,
  'multiplier': ?ActiveDoubleWindowDto._write_multiplier(instance.multiplier),
};
