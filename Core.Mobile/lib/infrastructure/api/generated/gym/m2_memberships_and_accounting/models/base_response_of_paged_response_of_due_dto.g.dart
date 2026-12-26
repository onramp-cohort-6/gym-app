// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_paged_response_of_due_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfPagedResponseOfDueDto
_$BaseResponseOfPagedResponseOfDueDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfPagedResponseOfDueDto(
    payload: json['payload'] == null
        ? null
        : PagedResponseOfDueDto.fromJson(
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
        BaseResponseOfPagedResponseOfDueDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfPagedResponseOfDueDto._readExtras(
            BaseResponseOfPagedResponseOfDueDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfPagedResponseOfDueDtoToJson(
  BaseResponseOfPagedResponseOfDueDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
