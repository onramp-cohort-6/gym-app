// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_space_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfSpaceDto _$BaseResponseOfSpaceDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfSpaceDto(
    payload: json['payload'] == null
        ? null
        : SpaceDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfSpaceDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfSpaceDto._readExtras(
            BaseResponseOfSpaceDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfSpaceDtoToJson(
  BaseResponseOfSpaceDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
