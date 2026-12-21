// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_list_response_of_service_session_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfListResponseOfServiceSessionDto
_$BaseResponseOfListResponseOfServiceSessionDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfListResponseOfServiceSessionDto(
    payload: json['payload'] == null
        ? null
        : ListResponseOfServiceSessionDto.fromJson(
            json['payload'] as Map<String, dynamic>,
          ),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfListResponseOfServiceSessionDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfListResponseOfServiceSessionDto._readExtras(
            BaseResponseOfListResponseOfServiceSessionDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfListResponseOfServiceSessionDtoToJson(
  BaseResponseOfListResponseOfServiceSessionDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
