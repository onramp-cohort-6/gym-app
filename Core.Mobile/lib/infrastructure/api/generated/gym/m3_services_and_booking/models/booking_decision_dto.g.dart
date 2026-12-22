// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'booking_decision_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BookingDecisionDto _$BookingDecisionDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status', 'decidedAt'],
    disallowNullValues: const ['id', 'status'],
  );
  return BookingDecisionDto(
    id: json['id'] as String,
    status: BookingDecisionDto._read_status(json['status']),
    decidedAt: json['decidedAt'] as String?,
    additionalProperties:
        BookingDecisionDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BookingDecisionDto._readExtras(
            BookingDecisionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BookingDecisionDtoToJson(BookingDecisionDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'status': ?BookingDecisionDto._write_status(instance.status),
      'decidedAt': instance.decidedAt,
    };
