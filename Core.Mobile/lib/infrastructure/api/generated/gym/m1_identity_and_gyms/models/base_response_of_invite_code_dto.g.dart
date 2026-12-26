// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_invite_code_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfInviteCodeDto _$BaseResponseOfInviteCodeDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfInviteCodeDto(
    payload: json['payload'] == null
        ? null
        : InviteCodeDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfInviteCodeDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfInviteCodeDto._readExtras(
            BaseResponseOfInviteCodeDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfInviteCodeDtoToJson(
  BaseResponseOfInviteCodeDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
