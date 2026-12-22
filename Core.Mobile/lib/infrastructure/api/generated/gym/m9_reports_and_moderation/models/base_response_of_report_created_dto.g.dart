// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_report_created_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfReportCreatedDto _$BaseResponseOfReportCreatedDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfReportCreatedDto(
    payload: json['payload'] == null
        ? null
        : ReportCreatedDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfReportCreatedDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfReportCreatedDto._readExtras(
            BaseResponseOfReportCreatedDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfReportCreatedDtoToJson(
  BaseResponseOfReportCreatedDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
