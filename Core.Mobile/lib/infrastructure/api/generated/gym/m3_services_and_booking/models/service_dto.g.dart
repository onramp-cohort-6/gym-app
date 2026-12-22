// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'service_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ServiceDto _$ServiceDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'name',
      'kind',
      'description',
      'durationMinutes',
      'price',
      'requiresApproval',
      'coaches',
      'nextSession',
      'isActive',
      'defaultCapacity',
      'spaceName',
      'requiresCoach',
    ],
    disallowNullValues: const [
      'id',
      'name',
      'kind',
      'durationMinutes',
      'requiresApproval',
      'coaches',
      'isActive',
      'defaultCapacity',
      'requiresCoach',
    ],
  );
  return ServiceDto(
    id: json['id'] as String,
    name: json['name'] as String,
    kind: ServiceDto._read_kind(json['kind']),
    description: json['description'] as String?,
    durationMinutes: ServiceDto._read_durationMinutes(json['durationMinutes']),
    price: json['price'] as num?,
    requiresApproval: json['requiresApproval'] as bool,
    coaches: (json['coaches'] as List<dynamic>)
        .map((e) => CoachRef.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextSession: json['nextSession'] == null
        ? null
        : NextSessionDto.fromJson(json['nextSession'] as Map<String, dynamic>),
    isActive: json['isActive'] as bool,
    defaultCapacity: ServiceDto._read_defaultCapacity(json['defaultCapacity']),
    spaceName: json['spaceName'] as String?,
    requiresCoach: json['requiresCoach'] as bool,
    additionalProperties:
        ServiceDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ServiceDto._readExtras(
            ServiceDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ServiceDtoToJson(ServiceDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'name': instance.name,
      'kind': ?ServiceDto._write_kind(instance.kind),
      'description': instance.description,
      'durationMinutes': ?ServiceDto._write_durationMinutes(
        instance.durationMinutes,
      ),
      'price': instance.price,
      'requiresApproval': instance.requiresApproval,
      'coaches': instance.coaches.map((e) => e.toJson()).toList(),
      'nextSession': instance.nextSession?.toJson(),
      'isActive': instance.isActive,
      'defaultCapacity': ?ServiceDto._write_defaultCapacity(
        instance.defaultCapacity,
      ),
      'spaceName': instance.spaceName,
      'requiresCoach': instance.requiresCoach,
    };
