// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'booking_state_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BookingStateDto _$BookingStateDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status'],
    disallowNullValues: const ['id', 'status'],
  );
  return BookingStateDto(
    id: json['id'] as String,
    status: BookingStateDto._read_status(json['status']),
    additionalProperties:
        BookingStateDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BookingStateDto._readExtras(
            BookingStateDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BookingStateDtoToJson(BookingStateDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'status': ?BookingStateDto._write_status(instance.status),
    };
