// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_report_case_action_result_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfReportCaseActionResultDto
_$BaseResponseOfReportCaseActionResultDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfReportCaseActionResultDto(
    payload: json['payload'] == null
        ? null
        : ReportCaseActionResultDto.fromJson(
            json['payload'] as Map<String, dynamic>,
          ),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfReportCaseActionResultDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfReportCaseActionResultDto._readExtras(
            BaseResponseOfReportCaseActionResultDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfReportCaseActionResultDtoToJson(
  BaseResponseOfReportCaseActionResultDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
