// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_coach_bookings_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfCoachBookingsDto _$BaseResponseOfCoachBookingsDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfCoachBookingsDto(
    payload: json['payload'] == null
        ? null
        : CoachBookingsDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfCoachBookingsDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfCoachBookingsDto._readExtras(
            BaseResponseOfCoachBookingsDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfCoachBookingsDtoToJson(
  BaseResponseOfCoachBookingsDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
