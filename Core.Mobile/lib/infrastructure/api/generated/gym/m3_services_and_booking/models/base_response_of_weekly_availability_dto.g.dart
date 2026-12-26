// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_weekly_availability_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfWeeklyAvailabilityDto
_$BaseResponseOfWeeklyAvailabilityDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfWeeklyAvailabilityDto(
    payload: json['payload'] == null
        ? null
        : WeeklyAvailabilityDto.fromJson(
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
        BaseResponseOfWeeklyAvailabilityDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfWeeklyAvailabilityDto._readExtras(
            BaseResponseOfWeeklyAvailabilityDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfWeeklyAvailabilityDtoToJson(
  BaseResponseOfWeeklyAvailabilityDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
