// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'hide_content_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

HideContentRequest _$HideContentRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['reason'],
    disallowNullValues: const ['reason'],
  );
  return HideContentRequest(
    reason: json['reason'] as String,
    additionalProperties:
        HideContentRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : HideContentRequest._readExtras(
            HideContentRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$HideContentRequestToJson(HideContentRequest instance) =>
    <String, dynamic>{'reason': instance.reason};
