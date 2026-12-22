// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_post_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreatePostRequest _$CreatePostRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['type', 'caption', 'mediaAssetId'],
    disallowNullValues: const ['type'],
  );
  return CreatePostRequest(
    type: CreatePostRequest._read_type(json['type']),
    caption: json['caption'] as String?,
    mediaAssetId: json['mediaAssetId'] as String?,
    additionalProperties:
        CreatePostRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CreatePostRequest._readExtras(
            CreatePostRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreatePostRequestToJson(CreatePostRequest instance) =>
    <String, dynamic>{
      'type': ?CreatePostRequest._write_type(instance.type),
      'caption': instance.caption,
      'mediaAssetId': instance.mediaAssetId,
    };
