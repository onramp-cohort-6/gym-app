// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'report_case_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReportCaseRowDto _$ReportCaseRowDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'targetType',
      'status',
      'reportCount',
      'firstReportedAt',
      'reportedUser',
      'preview',
    ],
    disallowNullValues: const [
      'id',
      'targetType',
      'status',
      'reportCount',
      'firstReportedAt',
      'reportedUser',
      'preview',
    ],
  );
  return ReportCaseRowDto(
    id: json['id'] as String,
    targetType: ReportCaseRowDto._read_targetType(json['targetType']),
    status: ReportCaseRowDto._read_status(json['status']),
    reportCount: ReportCaseRowDto._read_reportCount(json['reportCount']),
    firstReportedAt: json['firstReportedAt'] as String,
    reportedUser: MemberRef.fromJson(
      json['reportedUser'] as Map<String, dynamic>,
    ),
    preview: ReportPreviewDto.fromJson(json['preview'] as Map<String, dynamic>),
    additionalProperties:
        ReportCaseRowDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ReportCaseRowDto._readExtras(
            ReportCaseRowDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReportCaseRowDtoToJson(ReportCaseRowDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'targetType': ?ReportCaseRowDto._write_targetType(instance.targetType),
      'status': ?ReportCaseRowDto._write_status(instance.status),
      'reportCount': ?ReportCaseRowDto._write_reportCount(instance.reportCount),
      'firstReportedAt': instance.firstReportedAt,
      'reportedUser': instance.reportedUser.toJson(),
      'preview': instance.preview.toJson(),
    };
