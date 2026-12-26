// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_reservation_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateReservationRequest _$CreateReservationRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['itemId', 'quantity', 'payWith'],
    disallowNullValues: const ['itemId', 'quantity', 'payWith'],
  );
  return CreateReservationRequest(
    itemId: json['itemId'] as String,
    quantity: CreateReservationRequest._read_quantity(json['quantity']),
    payWith: CreateReservationRequest._read_payWith(json['payWith']),
    additionalProperties:
        CreateReservationRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CreateReservationRequest._readExtras(
            CreateReservationRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreateReservationRequestToJson(
  CreateReservationRequest instance,
) => <String, dynamic>{
  'itemId': instance.itemId,
  'quantity': ?CreateReservationRequest._write_quantity(instance.quantity),
  'payWith': ?CreateReservationRequest._write_payWith(instance.payWith),
};
