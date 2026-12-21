// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'media_upload_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MediaUploadDto _$MediaUploadDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'uploadUrl', 'headers', 'expiresAt'],
    disallowNullValues: const ['id', 'uploadUrl', 'headers', 'expiresAt'],
  );
  return MediaUploadDto(
    id: json['id'] as String,
    uploadUrl: json['uploadUrl'] as String,
    headers: Map<String, String>.from(json['headers'] as Map),
    expiresAt: json['expiresAt'] as String,
    additionalProperties:
        MediaUploadDto._extras(json, 'additionalProperties') == null
        ? const {}
        : MediaUploadDto._readExtras(
            MediaUploadDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MediaUploadDtoToJson(MediaUploadDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'uploadUrl': instance.uploadUrl,
      'headers': instance.headers,
      'expiresAt': instance.expiresAt,
    };
