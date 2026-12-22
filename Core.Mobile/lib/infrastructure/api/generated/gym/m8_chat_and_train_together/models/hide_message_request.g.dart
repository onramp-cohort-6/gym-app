// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'hide_message_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

HideMessageRequest _$HideMessageRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['reason'],
    disallowNullValues: const ['reason'],
  );
  return HideMessageRequest(
    reason: json['reason'] as String,
    additionalProperties:
        HideMessageRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : HideMessageRequest._readExtras(
            HideMessageRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$HideMessageRequestToJson(HideMessageRequest instance) =>
    <String, dynamic>{'reason': instance.reason};
