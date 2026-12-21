// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'receipt_line_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReceiptLineDto _$ReceiptLineDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['description', 'amount'],
    disallowNullValues: const ['description', 'amount'],
  );
  return ReceiptLineDto(
    description: json['description'] as String,
    amount: json['amount'] as num,
    additionalProperties:
        ReceiptLineDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ReceiptLineDto._readExtras(
            ReceiptLineDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReceiptLineDtoToJson(ReceiptLineDto instance) =>
    <String, dynamic>{
      'description': instance.description,
      'amount': instance.amount,
    };
