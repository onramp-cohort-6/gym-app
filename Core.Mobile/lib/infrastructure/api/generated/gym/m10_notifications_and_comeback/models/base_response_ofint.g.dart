// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_ofint.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfint _$BaseResponseOfintFromJson(Map<String, dynamic> json) {
  $checkKeys(json, disallowNullValues: const ['payload', 'status']);
  return BaseResponseOfint(
    payload: BaseResponseOfint._read_payload(json['payload']),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfint._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfint._readExtras(
            BaseResponseOfint._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfintToJson(BaseResponseOfint instance) =>
    <String, dynamic>{
      'payload': ?BaseResponseOfint._write_payload(instance.payload),
      'status': ?instance.status,
      'message': ?instance.message,
      'errors': ?instance.errors,
      'code': ?instance.code,
    };
