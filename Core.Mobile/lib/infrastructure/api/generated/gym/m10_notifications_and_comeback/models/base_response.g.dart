// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponse _$BaseResponseFromJson(Map<String, dynamic> json) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponse(
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponse._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponse._readExtras(
            BaseResponse._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseToJson(BaseResponse instance) =>
    <String, dynamic>{
      'status': ?instance.status,
      'message': ?instance.message,
      'errors': ?instance.errors,
      'code': ?instance.code,
    };
