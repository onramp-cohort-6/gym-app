// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_list_response_of_membership_plan_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfListResponseOfMembershipPlanDto
_$BaseResponseOfListResponseOfMembershipPlanDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfListResponseOfMembershipPlanDto(
    payload: json['payload'] == null
        ? null
        : ListResponseOfMembershipPlanDto.fromJson(
            json['payload'] as Map<String, dynamic>,
          ),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfListResponseOfMembershipPlanDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfListResponseOfMembershipPlanDto._readExtras(
            BaseResponseOfListResponseOfMembershipPlanDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfListResponseOfMembershipPlanDtoToJson(
  BaseResponseOfListResponseOfMembershipPlanDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
