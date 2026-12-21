// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_check_in_result_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfCheckInResultDto _$BaseResponseOfCheckInResultDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfCheckInResultDto(
    payload: json['payload'] == null
        ? null
        : CheckInResultDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfCheckInResultDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfCheckInResultDto._readExtras(
            BaseResponseOfCheckInResultDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfCheckInResultDtoToJson(
  BaseResponseOfCheckInResultDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
