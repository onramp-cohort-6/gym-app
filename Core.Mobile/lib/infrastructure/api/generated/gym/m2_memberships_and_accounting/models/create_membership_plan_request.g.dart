// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_membership_plan_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateMembershipPlanRequest _$CreateMembershipPlanRequestFromJson(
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
  return CreateMembershipPlanRequest(
    name: json['name'] as String,
    description: json['description'] as String?,
    durationDays: CreateMembershipPlanRequest._read_durationDays(
      json['durationDays'],
    ),
    price: json['price'] as num,
    sortOrder: CreateMembershipPlanRequest._read_sortOrder(json['sortOrder']),
    additionalProperties:
        CreateMembershipPlanRequest._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : CreateMembershipPlanRequest._readExtras(
            CreateMembershipPlanRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreateMembershipPlanRequestToJson(
  CreateMembershipPlanRequest instance,
) => <String, dynamic>{
  'name': instance.name,
  'description': instance.description,
  'durationDays': ?CreateMembershipPlanRequest._write_durationDays(
    instance.durationDays,
  ),
  'price': instance.price,
  'sortOrder': ?CreateMembershipPlanRequest._write_sortOrder(
    instance.sortOrder,
  ),
};
