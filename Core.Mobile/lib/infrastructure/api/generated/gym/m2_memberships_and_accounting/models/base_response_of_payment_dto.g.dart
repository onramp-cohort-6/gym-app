// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_payment_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfPaymentDto _$BaseResponseOfPaymentDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfPaymentDto(
    payload: json['payload'] == null
        ? null
        : PaymentDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfPaymentDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfPaymentDto._readExtras(
            BaseResponseOfPaymentDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfPaymentDtoToJson(
  BaseResponseOfPaymentDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
