// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_join_code_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfJoinCodeDto _$BaseResponseOfJoinCodeDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfJoinCodeDto(
    payload: json['payload'] == null
        ? null
        : JoinCodeDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfJoinCodeDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfJoinCodeDto._readExtras(
            BaseResponseOfJoinCodeDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfJoinCodeDtoToJson(
  BaseResponseOfJoinCodeDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
