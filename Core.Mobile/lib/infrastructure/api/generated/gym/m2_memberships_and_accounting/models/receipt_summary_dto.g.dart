// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'receipt_summary_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReceiptSummaryDto _$ReceiptSummaryDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['paymentId', 'receiptNumber', 'paidAt', 'amount'],
    disallowNullValues: const [
      'paymentId',
      'receiptNumber',
      'paidAt',
      'amount',
    ],
  );
  return ReceiptSummaryDto(
    paymentId: json['paymentId'] as String,
    receiptNumber: json['receiptNumber'] as String,
    paidAt: json['paidAt'] as String,
    amount: json['amount'] as num,
    additionalProperties:
        ReceiptSummaryDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ReceiptSummaryDto._readExtras(
            ReceiptSummaryDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReceiptSummaryDtoToJson(ReceiptSummaryDto instance) =>
    <String, dynamic>{
      'paymentId': instance.paymentId,
      'receiptNumber': instance.receiptNumber,
      'paidAt': instance.paidAt,
      'amount': instance.amount,
    };
