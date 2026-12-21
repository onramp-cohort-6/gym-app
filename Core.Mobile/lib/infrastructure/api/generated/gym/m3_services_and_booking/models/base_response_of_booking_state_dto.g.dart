// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_booking_state_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfBookingStateDto _$BaseResponseOfBookingStateDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfBookingStateDto(
    payload: json['payload'] == null
        ? null
        : BookingStateDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfBookingStateDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfBookingStateDto._readExtras(
            BaseResponseOfBookingStateDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfBookingStateDtoToJson(
  BaseResponseOfBookingStateDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
