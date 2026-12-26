// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_paged_response_of_comeback_case_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfPagedResponseOfComebackCaseDto
_$BaseResponseOfPagedResponseOfComebackCaseDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfPagedResponseOfComebackCaseDto(
    payload: json['payload'] == null
        ? null
        : PagedResponseOfComebackCaseDto.fromJson(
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
        BaseResponseOfPagedResponseOfComebackCaseDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfPagedResponseOfComebackCaseDto._readExtras(
            BaseResponseOfPagedResponseOfComebackCaseDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfPagedResponseOfComebackCaseDtoToJson(
  BaseResponseOfPagedResponseOfComebackCaseDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
