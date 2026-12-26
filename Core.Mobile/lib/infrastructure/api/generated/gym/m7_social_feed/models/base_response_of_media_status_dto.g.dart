// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_media_status_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfMediaStatusDto _$BaseResponseOfMediaStatusDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfMediaStatusDto(
    payload: json['payload'] == null
        ? null
        : MediaStatusDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfMediaStatusDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfMediaStatusDto._readExtras(
            BaseResponseOfMediaStatusDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfMediaStatusDtoToJson(
  BaseResponseOfMediaStatusDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
