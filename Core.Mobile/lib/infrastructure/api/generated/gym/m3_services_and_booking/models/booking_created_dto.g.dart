// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'booking_created_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BookingCreatedDto _$BookingCreatedDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status', 'session'],
    disallowNullValues: const ['id', 'status', 'session'],
  );
  return BookingCreatedDto(
    id: json['id'] as String,
    status: BookingCreatedDto._read_status(json['status']),
    session: BookingSessionSummaryDto.fromJson(
      json['session'] as Map<String, dynamic>,
    ),
    additionalProperties:
        BookingCreatedDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BookingCreatedDto._readExtras(
            BookingCreatedDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BookingCreatedDtoToJson(BookingCreatedDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'status': ?BookingCreatedDto._write_status(instance.status),
      'session': instance.session.toJson(),
    };
