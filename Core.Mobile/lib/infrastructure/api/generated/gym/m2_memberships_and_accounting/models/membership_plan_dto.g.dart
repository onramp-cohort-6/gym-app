// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'membership_plan_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MembershipPlanDto _$MembershipPlanDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'name',
      'description',
      'durationDays',
      'price',
      'isActive',
      'sortOrder',
    ],
    disallowNullValues: const [
      'id',
      'name',
      'durationDays',
      'price',
      'isActive',
      'sortOrder',
    ],
  );
  return MembershipPlanDto(
    id: json['id'] as String,
    name: json['name'] as String,
    description: json['description'] as String?,
    durationDays: MembershipPlanDto._read_durationDays(json['durationDays']),
    price: json['price'] as num,
    isActive: json['isActive'] as bool,
    sortOrder: MembershipPlanDto._read_sortOrder(json['sortOrder']),
    additionalProperties:
        MembershipPlanDto._extras(json, 'additionalProperties') == null
        ? const {}
        : MembershipPlanDto._readExtras(
            MembershipPlanDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MembershipPlanDtoToJson(
  MembershipPlanDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'name': instance.name,
  'description': instance.description,
  'durationDays': ?MembershipPlanDto._write_durationDays(instance.durationDays),
  'price': instance.price,
  'isActive': instance.isActive,
  'sortOrder': ?MembershipPlanDto._write_sortOrder(instance.sortOrder),
};
