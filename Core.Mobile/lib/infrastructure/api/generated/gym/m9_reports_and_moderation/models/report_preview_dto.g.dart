// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'report_preview_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReportPreviewDto _$ReportPreviewDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(json, requiredKeys: const ['textCopy', 'thumbnailUrl']);
  return ReportPreviewDto(
    textCopy: json['textCopy'] as String?,
    thumbnailUrl: json['thumbnailUrl'] as String?,
    additionalProperties:
        ReportPreviewDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ReportPreviewDto._readExtras(
            ReportPreviewDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReportPreviewDtoToJson(ReportPreviewDto instance) =>
    <String, dynamic>{
      'textCopy': instance.textCopy,
      'thumbnailUrl': instance.thumbnailUrl,
    };
