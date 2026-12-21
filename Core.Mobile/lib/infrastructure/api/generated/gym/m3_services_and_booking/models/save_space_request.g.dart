// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'save_space_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SaveSpaceRequest _$SaveSpaceRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'name',
      'concurrentSessions',
      'slotMinutes',
      'isActive',
      'hours',
    ],
    disallowNullValues: const [
      'name',
      'concurrentSessions',
      'isActive',
      'hours',
    ],
  );
  return SaveSpaceRequest(
    name: json['name'] as String,
    concurrentSessions: SaveSpaceRequest._read_concurrentSessions(
      json['concurrentSessions'],
    ),
    slotMinutes: SaveSpaceRequest._read_slotMinutes(json['slotMinutes']),
    isActive: json['isActive'] as bool,
    hours: (json['hours'] as List<dynamic>)
        .map((e) => SpaceHoursDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        SaveSpaceRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : SaveSpaceRequest._readExtras(
            SaveSpaceRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SaveSpaceRequestToJson(SaveSpaceRequest instance) =>
    <String, dynamic>{
      'name': instance.name,
      'concurrentSessions': ?SaveSpaceRequest._write_concurrentSessions(
        instance.concurrentSessions,
      ),
      'slotMinutes': SaveSpaceRequest._write_slotMinutes(instance.slotMinutes),
      'isActive': instance.isActive,
      'hours': instance.hours.map((e) => e.toJson()).toList(),
    };
