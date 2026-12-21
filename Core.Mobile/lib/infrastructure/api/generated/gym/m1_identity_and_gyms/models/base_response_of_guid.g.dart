// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_guid.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfGuid _$BaseResponseOfGuidFromJson(Map<String, dynamic> json) {
  $checkKeys(json, disallowNullValues: const ['payload', 'status']);
  return BaseResponseOfGuid(
    payload: json['payload'] as String?,
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfGuid._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfGuid._readExtras(
            BaseResponseOfGuid._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfGuidToJson(BaseResponseOfGuid instance) =>
    <String, dynamic>{
      'payload': ?instance.payload,
      'status': ?instance.status,
      'message': ?instance.message,
      'errors': ?instance.errors,
      'code': ?instance.code,
    };
