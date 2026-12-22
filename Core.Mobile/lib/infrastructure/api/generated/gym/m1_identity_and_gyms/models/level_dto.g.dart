// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'level_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

LevelDto _$LevelDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['number', 'name', 'minLifetimePoints'],
    disallowNullValues: const ['number', 'name', 'minLifetimePoints'],
  );
  return LevelDto(
    number: LevelDto._read_number(json['number']),
    name: json['name'] as String,
    minLifetimePoints: LevelDto._read_minLifetimePoints(
      json['minLifetimePoints'],
    ),
    additionalProperties: LevelDto._extras(json, 'additionalProperties') == null
        ? const {}
        : LevelDto._readExtras(LevelDto._extras(json, 'additionalProperties')),
  );
}

Map<String, dynamic> _$LevelDtoToJson(LevelDto instance) => <String, dynamic>{
  'number': ?LevelDto._write_number(instance.number),
  'name': instance.name,
  'minLifetimePoints': ?LevelDto._write_minLifetimePoints(
    instance.minLifetimePoints,
  ),
};
