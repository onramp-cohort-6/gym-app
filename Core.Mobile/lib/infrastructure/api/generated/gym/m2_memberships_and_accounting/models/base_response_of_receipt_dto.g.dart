// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_receipt_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfReceiptDto _$BaseResponseOfReceiptDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfReceiptDto(
    payload: json['payload'] == null
        ? null
        : ReceiptDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfReceiptDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfReceiptDto._readExtras(
            BaseResponseOfReceiptDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfReceiptDtoToJson(
  BaseResponseOfReceiptDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
