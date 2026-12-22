// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_media_upload_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfMediaUploadDto _$BaseResponseOfMediaUploadDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfMediaUploadDto(
    payload: json['payload'] == null
        ? null
        : MediaUploadDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfMediaUploadDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfMediaUploadDto._readExtras(
            BaseResponseOfMediaUploadDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfMediaUploadDtoToJson(
  BaseResponseOfMediaUploadDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
