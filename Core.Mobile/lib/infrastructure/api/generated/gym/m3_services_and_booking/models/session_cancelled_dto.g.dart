// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'session_cancelled_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SessionCancelledDto _$SessionCancelledDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status', 'bookingsCancelled'],
    disallowNullValues: const ['id', 'status', 'bookingsCancelled'],
  );
  return SessionCancelledDto(
    id: json['id'] as String,
    status: SessionCancelledDto._read_status(json['status']),
    bookingsCancelled: SessionCancelledDto._read_bookingsCancelled(
      json['bookingsCancelled'],
    ),
    additionalProperties:
        SessionCancelledDto._extras(json, 'additionalProperties') == null
        ? const {}
        : SessionCancelledDto._readExtras(
            SessionCancelledDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SessionCancelledDtoToJson(
  SessionCancelledDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'status': ?SessionCancelledDto._write_status(instance.status),
  'bookingsCancelled': ?SessionCancelledDto._write_bookingsCancelled(
    instance.bookingsCancelled,
  ),
};
