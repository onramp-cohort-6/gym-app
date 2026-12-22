// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'join_preview_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

JoinPreviewRequest _$JoinPreviewRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['code'],
    disallowNullValues: const ['code'],
  );
  return JoinPreviewRequest(
    code: json['code'] as String,
    additionalProperties:
        JoinPreviewRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : JoinPreviewRequest._readExtras(
            JoinPreviewRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$JoinPreviewRequestToJson(JoinPreviewRequest instance) =>
    <String, dynamic>{'code': instance.code};
