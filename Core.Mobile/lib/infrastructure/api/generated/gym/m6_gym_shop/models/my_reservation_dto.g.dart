// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'my_reservation_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MyReservationDto _$MyReservationDtoFromJson(Map<String, dynamic> json) {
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
    ],
  );
  return MyReservationDto(
    id: json['id'] as String,
    reservationNumber: json['reservationNumber'] as String,
    itemId: json['itemId'] as String,
    itemName: json['itemName'] as String,
    photoUrl: json['photoUrl'] as String?,
    quantity: MyReservationDto._read_quantity(json['quantity']),
    status: MyReservationDto._read_status(json['status']),
    payWith: MyReservationDto._read_payWith(json['payWith']),
    pointsSpent: MyReservationDto._read_pointsSpent(json['pointsSpent']),
    amountDue: json['amountDue'] as num,
    reservedAt: json['reservedAt'] as String,
    expiresAt: json['expiresAt'] as String,
    canCancel: json['canCancel'] as bool,
    additionalProperties:
        MyReservationDto._extras(json, 'additionalProperties') == null
        ? const {}
        : MyReservationDto._readExtras(
            MyReservationDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MyReservationDtoToJson(MyReservationDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'reservationNumber': instance.reservationNumber,
      'itemId': instance.itemId,
      'itemName': instance.itemName,
      'photoUrl': instance.photoUrl,
      'quantity': ?MyReservationDto._write_quantity(instance.quantity),
      'status': ?MyReservationDto._write_status(instance.status),
      'payWith': ?MyReservationDto._write_payWith(instance.payWith),
      'pointsSpent': ?MyReservationDto._write_pointsSpent(instance.pointsSpent),
      'amountDue': instance.amountDue,
      'reservedAt': instance.reservedAt,
      'expiresAt': instance.expiresAt,
      'canCancel': instance.canCancel,
    };
