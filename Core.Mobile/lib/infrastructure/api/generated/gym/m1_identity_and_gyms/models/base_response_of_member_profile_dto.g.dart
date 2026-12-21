// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_member_profile_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfMemberProfileDto _$BaseResponseOfMemberProfileDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfMemberProfileDto(
    payload: json['payload'] == null
        ? null
        : MemberProfileDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfMemberProfileDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfMemberProfileDto._readExtras(
            BaseResponseOfMemberProfileDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfMemberProfileDtoToJson(
  BaseResponseOfMemberProfileDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
