// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'staff_reservation_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

StaffReservationDto _$StaffReservationDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'reservationNumber',
      'itemId',
      'itemName',
      'photoUrl',
      'quantity',
      'status',
      'payWith',
      'pointsSpent',
      'amountDue',
      'reservedAt',
      'expiresAt',
      'canCancel',
      'userId',
      'memberName',
      'handledByName',
      'collectedAt',
    ],
    disallowNullValues: const [
      'id',
      'reservationNumber',
      'itemId',
      'itemName',
      'quantity',
      'status',
      'payWith',
      'pointsSpent',
      'amountDue',
      'reservedAt',
      'expiresAt',
      'canCancel',
      'userId',
      'memberName',
    ],
  );
  return StaffReservationDto(
    id: json['id'] as String,
    reservationNumber: json['reservationNumber'] as String,
    itemId: json['itemId'] as String,
    itemName: json['itemName'] as String,
    photoUrl: json['photoUrl'] as String?,
    quantity: StaffReservationDto._read_quantity(json['quantity']),
    status: StaffReservationDto._read_status(json['status']),
    payWith: StaffReservationDto._read_payWith(json['payWith']),
    pointsSpent: StaffReservationDto._read_pointsSpent(json['pointsSpent']),
    amountDue: json['amountDue'] as num,
    reservedAt: json['reservedAt'] as String,
    expiresAt: json['expiresAt'] as String,
    canCancel: json['canCancel'] as bool,
    userId: json['userId'] as String,
    memberName: json['memberName'] as String,
    handledByName: json['handledByName'] as String?,
    collectedAt: json['collectedAt'] as String?,
    additionalProperties:
        StaffReservationDto._extras(json, 'additionalProperties') == null
        ? const {}
        : StaffReservationDto._readExtras(
            StaffReservationDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$StaffReservationDtoToJson(
  StaffReservationDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'reservationNumber': instance.reservationNumber,
  'itemId': instance.itemId,
  'itemName': instance.itemName,
  'photoUrl': instance.photoUrl,
  'quantity': ?StaffReservationDto._write_quantity(instance.quantity),
  'status': ?StaffReservationDto._write_status(instance.status),
  'payWith': ?StaffReservationDto._write_payWith(instance.payWith),
  'pointsSpent': ?StaffReservationDto._write_pointsSpent(instance.pointsSpent),
  'amountDue': instance.amountDue,
  'reservedAt': instance.reservedAt,
  'expiresAt': instance.expiresAt,
  'canCancel': instance.canCancel,
  'userId': instance.userId,
  'memberName': instance.memberName,
  'handledByName': instance.handledByName,
  'collectedAt': instance.collectedAt,
};
