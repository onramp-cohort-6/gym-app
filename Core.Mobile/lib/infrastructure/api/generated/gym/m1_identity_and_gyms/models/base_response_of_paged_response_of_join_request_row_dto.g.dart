// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_paged_response_of_join_request_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfPagedResponseOfJoinRequestRowDto
_$BaseResponseOfPagedResponseOfJoinRequestRowDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfPagedResponseOfJoinRequestRowDto(
    payload: json['payload'] == null
        ? null
        : PagedResponseOfJoinRequestRowDto.fromJson(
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
        BaseResponseOfPagedResponseOfJoinRequestRowDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfPagedResponseOfJoinRequestRowDto._readExtras(
            BaseResponseOfPagedResponseOfJoinRequestRowDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfPagedResponseOfJoinRequestRowDtoToJson(
  BaseResponseOfPagedResponseOfJoinRequestRowDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
