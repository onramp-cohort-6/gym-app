// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'report_case_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReportCaseDto _$ReportCaseDtoFromJson(Map<String, dynamic> json) {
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
      'content',
      'reports',
      'actions',
    ],
    disallowNullValues: const [
      'id',
      'targetType',
      'status',
      'reportCount',
      'firstReportedAt',
      'reportedUser',
      'preview',
      'content',
      'reports',
      'actions',
    ],
  );
  return ReportCaseDto(
    id: json['id'] as String,
    targetType: ReportCaseDto._read_targetType(json['targetType']),
    status: ReportCaseDto._read_status(json['status']),
    reportCount: ReportCaseDto._read_reportCount(json['reportCount']),
    firstReportedAt: json['firstReportedAt'] as String,
    reportedUser: MemberRef.fromJson(
      json['reportedUser'] as Map<String, dynamic>,
    ),
    preview: ReportPreviewDto.fromJson(json['preview'] as Map<String, dynamic>),
    content: ReportContentDto.fromJson(json['content'] as Map<String, dynamic>),
    reports: (json['reports'] as List<dynamic>)
        .map((e) => ReportDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    actions: (json['actions'] as List<dynamic>)
        .map((e) => ModerationActionDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ReportCaseDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ReportCaseDto._readExtras(
            ReportCaseDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReportCaseDtoToJson(ReportCaseDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'targetType': ?ReportCaseDto._write_targetType(instance.targetType),
      'status': ?ReportCaseDto._write_status(instance.status),
      'reportCount': ?ReportCaseDto._write_reportCount(instance.reportCount),
      'firstReportedAt': instance.firstReportedAt,
      'reportedUser': instance.reportedUser.toJson(),
      'preview': instance.preview.toJson(),
      'content': instance.content.toJson(),
      'reports': instance.reports.map((e) => e.toJson()).toList(),
      'actions': instance.actions.map((e) => e.toJson()).toList(),
    };
