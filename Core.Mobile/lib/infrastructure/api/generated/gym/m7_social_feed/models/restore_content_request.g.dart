// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'restore_content_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

RestoreContentRequest _$RestoreContentRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, requiredKeys: const ['reason']);
  return RestoreContentRequest(
    reason: json['reason'] as String?,
    additionalProperties:
        RestoreContentRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : RestoreContentRequest._readExtras(
            RestoreContentRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$RestoreContentRequestToJson(
  RestoreContentRequest instance,
) => <String, dynamic>{'reason': instance.reason};
