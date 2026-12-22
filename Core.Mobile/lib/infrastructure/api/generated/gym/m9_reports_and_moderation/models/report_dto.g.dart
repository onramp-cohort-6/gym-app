// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'report_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReportDto _$ReportDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'reporter',
      'reason',
      'details',
      'reportedTextCopy',
      'createdAt',
    ],
    disallowNullValues: const ['reporter', 'reason', 'createdAt'],
  );
  return ReportDto(
    reporter: MemberRef.fromJson(json['reporter'] as Map<String, dynamic>),
    reason: ReportDto._read_reason(json['reason']),
    details: json['details'] as String?,
    reportedTextCopy: json['reportedTextCopy'] as String?,
    createdAt: json['createdAt'] as String,
    additionalProperties:
        ReportDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ReportDto._readExtras(
            ReportDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReportDtoToJson(ReportDto instance) => <String, dynamic>{
  'reporter': instance.reporter.toJson(),
  'reason': ?ReportDto._write_reason(instance.reason),
  'details': instance.details,
  'reportedTextCopy': instance.reportedTextCopy,
  'createdAt': instance.createdAt,
};
