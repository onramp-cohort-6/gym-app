// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_membership_plan_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfMembershipPlanDto _$ListResponseOfMembershipPlanDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfMembershipPlanDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => MembershipPlanDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfMembershipPlanDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : ListResponseOfMembershipPlanDto._readExtras(
            ListResponseOfMembershipPlanDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfMembershipPlanDtoToJson(
  ListResponseOfMembershipPlanDto instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
