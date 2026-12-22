// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_booking_created_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfBookingCreatedDto _$BaseResponseOfBookingCreatedDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfBookingCreatedDto(
    payload: json['payload'] == null
        ? null
        : BookingCreatedDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfBookingCreatedDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfBookingCreatedDto._readExtras(
            BaseResponseOfBookingCreatedDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfBookingCreatedDtoToJson(
  BaseResponseOfBookingCreatedDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
