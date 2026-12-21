// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_my_profile_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfMyProfileDto _$BaseResponseOfMyProfileDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfMyProfileDto(
    payload: json['payload'] == null
        ? null
        : MyProfileDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfMyProfileDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfMyProfileDto._readExtras(
            BaseResponseOfMyProfileDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfMyProfileDtoToJson(
  BaseResponseOfMyProfileDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
