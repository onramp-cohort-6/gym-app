// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_coach_plan_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfCoachPlanDto _$BaseResponseOfCoachPlanDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfCoachPlanDto(
    payload: json['payload'] == null
        ? null
        : CoachPlanDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfCoachPlanDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfCoachPlanDto._readExtras(
            BaseResponseOfCoachPlanDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfCoachPlanDtoToJson(
  BaseResponseOfCoachPlanDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
