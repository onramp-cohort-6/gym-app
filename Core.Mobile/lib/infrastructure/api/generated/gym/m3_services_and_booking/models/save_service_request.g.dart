// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'save_service_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SaveServiceRequest _$SaveServiceRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'name',
      'kind',
      'description',
      'durationMinutes',
      'defaultCapacity',
      'requiresCoach',
      'requiresApproval',
      'price',
      'isActive',
    ],
    disallowNullValues: const [
      'name',
      'kind',
      'durationMinutes',
      'defaultCapacity',
      'requiresCoach',
      'requiresApproval',
      'isActive',
    ],
  );
  return SaveServiceRequest(
    name: json['name'] as String,
    kind: SaveServiceRequest._read_kind(json['kind']),
    description: json['description'] as String?,
    durationMinutes: SaveServiceRequest._read_durationMinutes(
      json['durationMinutes'],
    ),
    defaultCapacity: SaveServiceRequest._read_defaultCapacity(
      json['defaultCapacity'],
    ),
    requiresCoach: json['requiresCoach'] as bool,
    requiresApproval: json['requiresApproval'] as bool,
    price: json['price'] as num?,
    isActive: json['isActive'] as bool,
    additionalProperties:
        SaveServiceRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : SaveServiceRequest._readExtras(
            SaveServiceRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SaveServiceRequestToJson(SaveServiceRequest instance) =>
    <String, dynamic>{
      'name': instance.name,
      'kind': ?SaveServiceRequest._write_kind(instance.kind),
      'description': instance.description,
      'durationMinutes': ?SaveServiceRequest._write_durationMinutes(
        instance.durationMinutes,
      ),
      'defaultCapacity': ?SaveServiceRequest._write_defaultCapacity(
        instance.defaultCapacity,
      ),
      'requiresCoach': instance.requiresCoach,
      'requiresApproval': instance.requiresApproval,
      'price': instance.price,
      'isActive': instance.isActive,
    };
