// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'report_content_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReportContentDto _$ReportContentDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['text', 'mediaUrl', 'thumbnailUrl', 'contentStatus'],
    disallowNullValues: const ['contentStatus'],
  );
  return ReportContentDto(
    text: json['text'] as String?,
    mediaUrl: json['mediaUrl'] as String?,
    thumbnailUrl: json['thumbnailUrl'] as String?,
    contentStatus: ReportContentDto._read_contentStatus(json['contentStatus']),
    additionalProperties:
        ReportContentDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ReportContentDto._readExtras(
            ReportContentDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReportContentDtoToJson(ReportContentDto instance) =>
    <String, dynamic>{
      'text': instance.text,
      'mediaUrl': instance.mediaUrl,
      'thumbnailUrl': instance.thumbnailUrl,
      'contentStatus': ?ReportContentDto._write_contentStatus(
        instance.contentStatus,
      ),
    };
