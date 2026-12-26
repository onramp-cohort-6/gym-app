// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'update_membership_plan_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

UpdateMembershipPlanRequest _$UpdateMembershipPlanRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'name',
      'description',
      'durationDays',
      'price',
      'sortOrder',
    ],
    disallowNullValues: const ['name', 'durationDays', 'price', 'sortOrder'],
  );
  return UpdateMembershipPlanRequest(
    name: json['name'] as String,
    description: json['description'] as String?,
    durationDays: UpdateMembershipPlanRequest._read_durationDays(
      json['durationDays'],
    ),
    price: json['price'] as num,
    sortOrder: UpdateMembershipPlanRequest._read_sortOrder(json['sortOrder']),
    additionalProperties:
        UpdateMembershipPlanRequest._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : UpdateMembershipPlanRequest._readExtras(
            UpdateMembershipPlanRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$UpdateMembershipPlanRequestToJson(
  UpdateMembershipPlanRequest instance,
) => <String, dynamic>{
  'name': instance.name,
  'description': instance.description,
  'durationDays': ?UpdateMembershipPlanRequest._write_durationDays(
    instance.durationDays,
  ),
  'price': instance.price,
  'sortOrder': ?UpdateMembershipPlanRequest._write_sortOrder(
    instance.sortOrder,
  ),
};
