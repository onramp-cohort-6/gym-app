// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'receipt_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReceiptDto _$ReceiptDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'paymentId',
      'receiptNumber',
      'gymName',
      'gymAddress',
      'gymPhone',
      'gymLogoUrl',
      'memberName',
      'memberNumber',
      'paidAt',
      'amount',
      'currency',
      'method',
      'kind',
      'lines',
      'recordedByName',
    ],
    disallowNullValues: const [
      'paymentId',
      'receiptNumber',
      'gymName',
      'memberName',
      'paidAt',
      'amount',
      'currency',
      'method',
      'kind',
      'lines',
      'recordedByName',
    ],
  );
  return ReceiptDto(
    paymentId: json['paymentId'] as String,
    receiptNumber: json['receiptNumber'] as String,
    gymName: json['gymName'] as String,
    gymAddress: json['gymAddress'] as String?,
    gymPhone: json['gymPhone'] as String?,
    gymLogoUrl: json['gymLogoUrl'] as String?,
    memberName: json['memberName'] as String,
    memberNumber: json['memberNumber'] as String?,
    paidAt: json['paidAt'] as String,
    amount: json['amount'] as num,
    currency: json['currency'] as String,
    method: ReceiptDto._read_method(json['method']),
    kind: ReceiptDto._read_kind(json['kind']),
    lines: (json['lines'] as List<dynamic>)
        .map((e) => ReceiptLineDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    recordedByName: json['recordedByName'] as String,
    additionalProperties:
        ReceiptDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ReceiptDto._readExtras(
            ReceiptDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReceiptDtoToJson(ReceiptDto instance) =>
    <String, dynamic>{
      'paymentId': instance.paymentId,
      'receiptNumber': instance.receiptNumber,
      'gymName': instance.gymName,
      'gymAddress': instance.gymAddress,
      'gymPhone': instance.gymPhone,
      'gymLogoUrl': instance.gymLogoUrl,
      'memberName': instance.memberName,
      'memberNumber': instance.memberNumber,
      'paidAt': instance.paidAt,
      'amount': instance.amount,
      'currency': instance.currency,
      'method': ?ReceiptDto._write_method(instance.method),
      'kind': ?ReceiptDto._write_kind(instance.kind),
      'lines': instance.lines.map((e) => e.toJson()).toList(),
      'recordedByName': instance.recordedByName,
    };
