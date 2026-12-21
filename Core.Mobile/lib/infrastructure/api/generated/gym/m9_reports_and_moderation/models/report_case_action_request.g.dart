// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'report_case_action_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReportCaseActionRequest _$ReportCaseActionRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['action', 'note'],
    disallowNullValues: const ['action'],
  );
  return ReportCaseActionRequest(
    action: ReportCaseActionRequest._read_action(json['action']),
    note: json['note'] as String?,
    additionalProperties:
        ReportCaseActionRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : ReportCaseActionRequest._readExtras(
            ReportCaseActionRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReportCaseActionRequestToJson(
  ReportCaseActionRequest instance,
) => <String, dynamic>{
  'action': ?ReportCaseActionRequest._write_action(instance.action),
  'note': instance.note,
};
