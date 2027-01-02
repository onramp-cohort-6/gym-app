// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_coach_plan_state_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfCoachPlanStateDto _$BaseResponseOfCoachPlanStateDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfCoachPlanStateDto(
    payload: json['payload'] == null
        ? null
        : CoachPlanStateDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfCoachPlanStateDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfCoachPlanStateDto._readExtras(
            BaseResponseOfCoachPlanStateDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfCoachPlanStateDtoToJson(
  BaseResponseOfCoachPlanStateDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
