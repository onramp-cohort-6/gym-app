// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'space_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SpaceDto _$SpaceDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'name',
      'concurrentSessions',
      'slotMinutes',
      'isActive',
      'hours',
    ],
    disallowNullValues: const [
      'id',
      'name',
      'concurrentSessions',
      'isActive',
      'hours',
    ],
  );
  return SpaceDto(
    id: json['id'] as String,
    name: json['name'] as String,
    concurrentSessions: SpaceDto._read_concurrentSessions(
      json['concurrentSessions'],
    ),
    slotMinutes: SpaceDto._read_slotMinutes(json['slotMinutes']),
    isActive: json['isActive'] as bool,
    hours: (json['hours'] as List<dynamic>)
        .map((e) => SpaceHoursDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties: SpaceDto._extras(json, 'additionalProperties') == null
        ? const {}
        : SpaceDto._readExtras(SpaceDto._extras(json, 'additionalProperties')),
  );
}

Map<String, dynamic> _$SpaceDtoToJson(SpaceDto instance) => <String, dynamic>{
  'id': instance.id,
  'name': instance.name,
  'concurrentSessions': ?SpaceDto._write_concurrentSessions(
    instance.concurrentSessions,
  ),
  'slotMinutes': SpaceDto._write_slotMinutes(instance.slotMinutes),
  'isActive': instance.isActive,
  'hours': instance.hours.map((e) => e.toJson()).toList(),
};
