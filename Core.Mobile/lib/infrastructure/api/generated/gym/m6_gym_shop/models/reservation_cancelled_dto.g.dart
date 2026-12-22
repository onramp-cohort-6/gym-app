// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'reservation_cancelled_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReservationCancelledDto _$ReservationCancelledDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status', 'pointsReturned', 'balance'],
    disallowNullValues: const ['id', 'status', 'pointsReturned'],
  );
  return ReservationCancelledDto(
    id: json['id'] as String,
    status: ReservationCancelledDto._read_status(json['status']),
    pointsReturned: ReservationCancelledDto._read_pointsReturned(
      json['pointsReturned'],
    ),
    balance: ReservationCancelledDto._read_balance(json['balance']),
    additionalProperties:
        ReservationCancelledDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ReservationCancelledDto._readExtras(
            ReservationCancelledDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReservationCancelledDtoToJson(
  ReservationCancelledDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'status': ?ReservationCancelledDto._write_status(instance.status),
  'pointsReturned': ?ReservationCancelledDto._write_pointsReturned(
    instance.pointsReturned,
  ),
  'balance': ReservationCancelledDto._write_balance(instance.balance),
};
