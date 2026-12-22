// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'waive_due_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

WaiveDueRequest _$WaiveDueRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['reason'],
    disallowNullValues: const ['reason'],
  );
  return WaiveDueRequest(
    reason: json['reason'] as String,
    additionalProperties:
        WaiveDueRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : WaiveDueRequest._readExtras(
            WaiveDueRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$WaiveDueRequestToJson(WaiveDueRequest instance) =>
    <String, dynamic>{'reason': instance.reason};
