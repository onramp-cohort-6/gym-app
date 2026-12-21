// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_service_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfServiceDto _$BaseResponseOfServiceDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfServiceDto(
    payload: json['payload'] == null
        ? null
        : ServiceDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfServiceDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfServiceDto._readExtras(
            BaseResponseOfServiceDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfServiceDtoToJson(
  BaseResponseOfServiceDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
