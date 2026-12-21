// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_booking_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateBookingRequest _$CreateBookingRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['sessionId', 'note'],
    disallowNullValues: const ['sessionId'],
  );
  return CreateBookingRequest(
    sessionId: json['sessionId'] as String,
    note: json['note'] as String?,
    additionalProperties:
        CreateBookingRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CreateBookingRequest._readExtras(
            CreateBookingRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreateBookingRequestToJson(
  CreateBookingRequest instance,
) => <String, dynamic>{'sessionId': instance.sessionId, 'note': instance.note};
