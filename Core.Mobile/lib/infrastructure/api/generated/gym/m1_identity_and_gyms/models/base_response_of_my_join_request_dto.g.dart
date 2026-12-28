// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_my_join_request_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfMyJoinRequestDto _$BaseResponseOfMyJoinRequestDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfMyJoinRequestDto(
    payload: json['payload'] == null
        ? null
        : MyJoinRequestDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfMyJoinRequestDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfMyJoinRequestDto._readExtras(
            BaseResponseOfMyJoinRequestDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfMyJoinRequestDtoToJson(
  BaseResponseOfMyJoinRequestDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
