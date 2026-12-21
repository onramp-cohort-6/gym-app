// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_reservation_cancelled_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfReservationCancelledDto
_$BaseResponseOfReservationCancelledDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfReservationCancelledDto(
    payload: json['payload'] == null
        ? null
        : ReservationCancelledDto.fromJson(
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
        BaseResponseOfReservationCancelledDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfReservationCancelledDto._readExtras(
            BaseResponseOfReservationCancelledDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfReservationCancelledDtoToJson(
  BaseResponseOfReservationCancelledDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
