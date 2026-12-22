// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'reservation_created_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReservationCreatedDto _$ReservationCreatedDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'reservationNumber',
      'status',
      'reservedAt',
      'expiresAt',
      'pointsSpent',
      'amountDue',
      'balance',
    ],
    disallowNullValues: const [
      'id',
      'reservationNumber',
      'status',
      'reservedAt',
      'expiresAt',
      'pointsSpent',
      'amountDue',
      'balance',
    ],
  );
  return ReservationCreatedDto(
    id: json['id'] as String,
    reservationNumber: json['reservationNumber'] as String,
    status: ReservationCreatedDto._read_status(json['status']),
    reservedAt: json['reservedAt'] as String,
    expiresAt: json['expiresAt'] as String,
    pointsSpent: ReservationCreatedDto._read_pointsSpent(json['pointsSpent']),
    amountDue: json['amountDue'] as num,
    balance: ReservationCreatedDto._read_balance(json['balance']),
    additionalProperties:
        ReservationCreatedDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ReservationCreatedDto._readExtras(
            ReservationCreatedDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReservationCreatedDtoToJson(
  ReservationCreatedDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'reservationNumber': instance.reservationNumber,
  'status': ?ReservationCreatedDto._write_status(instance.status),
  'reservedAt': instance.reservedAt,
  'expiresAt': instance.expiresAt,
  'pointsSpent': ?ReservationCreatedDto._write_pointsSpent(
    instance.pointsSpent,
  ),
  'amountDue': instance.amountDue,
  'balance': ?ReservationCreatedDto._write_balance(instance.balance),
};
