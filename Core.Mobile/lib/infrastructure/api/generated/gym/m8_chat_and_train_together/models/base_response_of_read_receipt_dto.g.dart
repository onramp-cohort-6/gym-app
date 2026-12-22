// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_read_receipt_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfReadReceiptDto _$BaseResponseOfReadReceiptDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfReadReceiptDto(
    payload: json['payload'] == null
        ? null
        : ReadReceiptDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfReadReceiptDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfReadReceiptDto._readExtras(
            BaseResponseOfReadReceiptDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfReadReceiptDtoToJson(
  BaseResponseOfReadReceiptDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
