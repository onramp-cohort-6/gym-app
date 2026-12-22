// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_paged_response_of_staff_check_in_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfPagedResponseOfStaffCheckInDto
_$BaseResponseOfPagedResponseOfStaffCheckInDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfPagedResponseOfStaffCheckInDto(
    payload: json['payload'] == null
        ? null
        : PagedResponseOfStaffCheckInDto.fromJson(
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
        BaseResponseOfPagedResponseOfStaffCheckInDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfPagedResponseOfStaffCheckInDto._readExtras(
            BaseResponseOfPagedResponseOfStaffCheckInDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfPagedResponseOfStaffCheckInDtoToJson(
  BaseResponseOfPagedResponseOfStaffCheckInDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
