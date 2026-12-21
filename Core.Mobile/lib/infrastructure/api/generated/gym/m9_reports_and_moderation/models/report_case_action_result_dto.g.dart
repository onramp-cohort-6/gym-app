// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'report_case_action_result_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReportCaseActionResultDto _$ReportCaseActionResultDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status', 'action'],
    disallowNullValues: const ['id', 'status', 'action'],
  );
  return ReportCaseActionResultDto(
    id: json['id'] as String,
    status: ReportCaseActionResultDto._read_status(json['status']),
    action: ModerationActionDto.fromJson(
      json['action'] as Map<String, dynamic>,
    ),
    additionalProperties:
        ReportCaseActionResultDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ReportCaseActionResultDto._readExtras(
            ReportCaseActionResultDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReportCaseActionResultDtoToJson(
  ReportCaseActionResultDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'status': ?ReportCaseActionResultDto._write_status(instance.status),
  'action': instance.action.toJson(),
};
