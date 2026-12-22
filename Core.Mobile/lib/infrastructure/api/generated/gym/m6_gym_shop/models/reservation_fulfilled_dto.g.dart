// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'reservation_fulfilled_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReservationFulfilledDto _$ReservationFulfilledDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status', 'collectedAt'],
    disallowNullValues: const ['id', 'status', 'collectedAt'],
  );
  return ReservationFulfilledDto(
    id: json['id'] as String,
    status: ReservationFulfilledDto._read_status(json['status']),
    collectedAt: json['collectedAt'] as String,
    additionalProperties:
        ReservationFulfilledDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ReservationFulfilledDto._readExtras(
            ReservationFulfilledDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReservationFulfilledDtoToJson(
  ReservationFulfilledDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'status': ?ReservationFulfilledDto._write_status(instance.status),
  'collectedAt': instance.collectedAt,
};
