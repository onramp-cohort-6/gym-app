// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'payment_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PaymentDto _$PaymentDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'member',
      'amount',
      'method',
      'kind',
      'paidAt',
      'receiptNumber',
      'recordedByName',
      'note',
      'dueIds',
    ],
    disallowNullValues: const [
      'id',
      'member',
      'amount',
      'method',
      'kind',
      'paidAt',
      'receiptNumber',
      'recordedByName',
      'dueIds',
    ],
  );
  return PaymentDto(
    id: json['id'] as String,
    member: MemberRef.fromJson(json['member'] as Map<String, dynamic>),
    amount: json['amount'] as num,
    method: PaymentDto._read_method(json['method']),
    kind: PaymentDto._read_kind(json['kind']),
    paidAt: json['paidAt'] as String,
    receiptNumber: json['receiptNumber'] as String,
    recordedByName: json['recordedByName'] as String,
    note: json['note'] as String?,
    dueIds: (json['dueIds'] as List<dynamic>).map((e) => e as String).toList(),
    additionalProperties:
        PaymentDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PaymentDto._readExtras(
            PaymentDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PaymentDtoToJson(PaymentDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'member': instance.member.toJson(),
      'amount': instance.amount,
      'method': ?PaymentDto._write_method(instance.method),
      'kind': ?PaymentDto._write_kind(instance.kind),
      'paidAt': instance.paidAt,
      'receiptNumber': instance.receiptNumber,
      'recordedByName': instance.recordedByName,
      'note': instance.note,
      'dueIds': instance.dueIds,
    };
