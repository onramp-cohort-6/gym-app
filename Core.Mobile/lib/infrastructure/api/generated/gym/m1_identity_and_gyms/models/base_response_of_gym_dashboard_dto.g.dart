// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_gym_dashboard_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfGymDashboardDto _$BaseResponseOfGymDashboardDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfGymDashboardDto(
    payload: json['payload'] == null
        ? null
        : GymDashboardDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfGymDashboardDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfGymDashboardDto._readExtras(
            BaseResponseOfGymDashboardDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfGymDashboardDtoToJson(
  BaseResponseOfGymDashboardDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
