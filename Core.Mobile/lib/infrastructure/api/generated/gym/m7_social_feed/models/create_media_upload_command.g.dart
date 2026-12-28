// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_media_upload_command.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateMediaUploadCommand _$CreateMediaUploadCommandFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['kind', 'mimeType', 'sizeBytes', 'width', 'height'],
    disallowNullValues: const [
      'kind',
      'mimeType',
      'sizeBytes',
      'width',
      'height',
    ],
  );
  return CreateMediaUploadCommand(
    kind: CreateMediaUploadCommand._read_kind(json['kind']),
    mimeType: json['mimeType'] as String,
    sizeBytes: CreateMediaUploadCommand._read_sizeBytes(json['sizeBytes']),
    width: CreateMediaUploadCommand._read_width(json['width']),
    height: CreateMediaUploadCommand._read_height(json['height']),
    durationSeconds: CreateMediaUploadCommand._read_durationSeconds(
      json['durationSeconds'],
    ),
    additionalProperties:
        CreateMediaUploadCommand._extras(json, 'additionalProperties') == null
        ? const {}
        : CreateMediaUploadCommand._readExtras(
            CreateMediaUploadCommand._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreateMediaUploadCommandToJson(
  CreateMediaUploadCommand instance,
) => <String, dynamic>{
  'kind': ?CreateMediaUploadCommand._write_kind(instance.kind),
  'mimeType': instance.mimeType,
  'sizeBytes': ?CreateMediaUploadCommand._write_sizeBytes(instance.sizeBytes),
  'width': ?CreateMediaUploadCommand._write_width(instance.width),
  'height': ?CreateMediaUploadCommand._write_height(instance.height),
  'durationSeconds': ?CreateMediaUploadCommand._write_durationSeconds(
    instance.durationSeconds,
  ),
};
