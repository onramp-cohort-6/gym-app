// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_report_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateReportRequest _$CreateReportRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['targetType', 'targetId', 'reason', 'details'],
    disallowNullValues: const ['targetType', 'targetId', 'reason'],
  );
  return CreateReportRequest(
    targetType: CreateReportRequest._read_targetType(json['targetType']),
    targetId: json['targetId'] as String,
    reason: CreateReportRequest._read_reason(json['reason']),
    details: json['details'] as String?,
    additionalProperties:
        CreateReportRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CreateReportRequest._readExtras(
            CreateReportRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreateReportRequestToJson(
  CreateReportRequest instance,
) => <String, dynamic>{
  'targetType': ?CreateReportRequest._write_targetType(instance.targetType),
  'targetId': instance.targetId,
  'reason': ?CreateReportRequest._write_reason(instance.reason),
  'details': instance.details,
};
