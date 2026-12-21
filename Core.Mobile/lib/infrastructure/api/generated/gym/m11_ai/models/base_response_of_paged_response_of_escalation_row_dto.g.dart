// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_paged_response_of_escalation_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfPagedResponseOfEscalationRowDto
_$BaseResponseOfPagedResponseOfEscalationRowDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfPagedResponseOfEscalationRowDto(
    payload: json['payload'] == null
        ? null
        : PagedResponseOfEscalationRowDto.fromJson(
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
        BaseResponseOfPagedResponseOfEscalationRowDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfPagedResponseOfEscalationRowDto._readExtras(
            BaseResponseOfPagedResponseOfEscalationRowDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfPagedResponseOfEscalationRowDtoToJson(
  BaseResponseOfPagedResponseOfEscalationRowDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
