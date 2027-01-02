// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'coach_booking_result_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CoachBookingResultDto _$CoachBookingResultDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['itemId', 'bookingId', 'bookingStatus', 'errorCode'],
    disallowNullValues: const ['itemId'],
  );
  return CoachBookingResultDto(
    itemId: json['itemId'] as String,
    bookingId: json['bookingId'] as String?,
    bookingStatus: CoachBookingResultDto._read_bookingStatus(
      json['bookingStatus'],
    ),
    errorCode: json['errorCode'] as String?,
    additionalProperties:
        CoachBookingResultDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CoachBookingResultDto._readExtras(
            CoachBookingResultDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CoachBookingResultDtoToJson(
  CoachBookingResultDto instance,
) => <String, dynamic>{
  'itemId': instance.itemId,
  'bookingId': instance.bookingId,
  'bookingStatus': CoachBookingResultDto._write_bookingStatus(
    instance.bookingStatus,
  ),
  'errorCode': instance.errorCode,
};
