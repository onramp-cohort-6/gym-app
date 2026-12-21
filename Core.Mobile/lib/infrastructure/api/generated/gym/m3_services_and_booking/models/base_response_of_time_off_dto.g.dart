// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_time_off_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfTimeOffDto _$BaseResponseOfTimeOffDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfTimeOffDto(
    payload: json['payload'] == null
        ? null
        : TimeOffDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfTimeOffDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfTimeOffDto._readExtras(
            BaseResponseOfTimeOffDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfTimeOffDtoToJson(
  BaseResponseOfTimeOffDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
