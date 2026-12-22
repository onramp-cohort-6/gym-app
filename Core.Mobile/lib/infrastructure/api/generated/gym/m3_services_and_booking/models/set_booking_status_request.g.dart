// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'set_booking_status_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SetBookingStatusRequest _$SetBookingStatusRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['status', 'note'],
    disallowNullValues: const ['status'],
  );
  return SetBookingStatusRequest(
    status: SetBookingStatusRequest._read_status(json['status']),
    note: json['note'] as String?,
    additionalProperties:
        SetBookingStatusRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : SetBookingStatusRequest._readExtras(
            SetBookingStatusRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SetBookingStatusRequestToJson(
  SetBookingStatusRequest instance,
) => <String, dynamic>{
  'status': ?SetBookingStatusRequest._write_status(instance.status),
  'note': instance.note,
};
