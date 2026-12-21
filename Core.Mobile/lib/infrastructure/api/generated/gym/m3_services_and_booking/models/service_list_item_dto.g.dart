// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'service_list_item_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ServiceListItemDto _$ServiceListItemDtoFromJson(Map<String, dynamic> json) {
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
    ],
    disallowNullValues: const [
      'id',
      'name',
      'kind',
      'durationMinutes',
      'requiresApproval',
      'coaches',
      'isActive',
    ],
  );
  return ServiceListItemDto(
    id: json['id'] as String,
    name: json['name'] as String,
    kind: ServiceListItemDto._read_kind(json['kind']),
    description: json['description'] as String?,
    durationMinutes: ServiceListItemDto._read_durationMinutes(
      json['durationMinutes'],
    ),
    price: json['price'] as num?,
    requiresApproval: json['requiresApproval'] as bool,
    coaches: (json['coaches'] as List<dynamic>)
        .map((e) => CoachRef.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextSession: json['nextSession'] == null
        ? null
        : NextSessionDto.fromJson(json['nextSession'] as Map<String, dynamic>),
    isActive: json['isActive'] as bool,
    additionalProperties:
        ServiceListItemDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ServiceListItemDto._readExtras(
            ServiceListItemDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ServiceListItemDtoToJson(ServiceListItemDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'name': instance.name,
      'kind': ?ServiceListItemDto._write_kind(instance.kind),
      'description': instance.description,
      'durationMinutes': ?ServiceListItemDto._write_durationMinutes(
        instance.durationMinutes,
      ),
      'price': instance.price,
      'requiresApproval': instance.requiresApproval,
      'coaches': instance.coaches.map((e) => e.toJson()).toList(),
      'nextSession': instance.nextSession?.toJson(),
      'isActive': instance.isActive,
    };
