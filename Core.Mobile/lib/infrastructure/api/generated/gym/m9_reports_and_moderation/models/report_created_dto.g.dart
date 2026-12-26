// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'report_created_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReportCreatedDto _$ReportCreatedDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'caseId'],
    disallowNullValues: const ['id', 'caseId'],
  );
  return ReportCreatedDto(
    id: json['id'] as String,
    caseId: json['caseId'] as String,
    additionalProperties:
        ReportCreatedDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ReportCreatedDto._readExtras(
            ReportCreatedDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReportCreatedDtoToJson(ReportCreatedDto instance) =>
    <String, dynamic>{'id': instance.id, 'caseId': instance.caseId};
