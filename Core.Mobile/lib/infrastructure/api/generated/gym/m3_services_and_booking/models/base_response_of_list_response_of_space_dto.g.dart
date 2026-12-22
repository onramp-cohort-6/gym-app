// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_list_response_of_space_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfListResponseOfSpaceDto
_$BaseResponseOfListResponseOfSpaceDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfListResponseOfSpaceDto(
    payload: json['payload'] == null
        ? null
        : ListResponseOfSpaceDto.fromJson(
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
        BaseResponseOfListResponseOfSpaceDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfListResponseOfSpaceDto._readExtras(
            BaseResponseOfListResponseOfSpaceDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfListResponseOfSpaceDtoToJson(
  BaseResponseOfListResponseOfSpaceDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
