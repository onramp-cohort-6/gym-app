// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'read_receipt_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReadReceiptDto _$ReadReceiptDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['lastReadAt'],
    disallowNullValues: const ['lastReadAt'],
  );
  return ReadReceiptDto(
    lastReadAt: json['lastReadAt'] as String,
    additionalProperties:
        ReadReceiptDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ReadReceiptDto._readExtras(
            ReadReceiptDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReadReceiptDtoToJson(ReadReceiptDto instance) =>
    <String, dynamic>{'lastReadAt': instance.lastReadAt};
