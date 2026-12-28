// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_member_removed_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfMemberRemovedDto _$BaseResponseOfMemberRemovedDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfMemberRemovedDto(
    payload: json['payload'] == null
        ? null
        : MemberRemovedDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfMemberRemovedDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfMemberRemovedDto._readExtras(
            BaseResponseOfMemberRemovedDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfMemberRemovedDtoToJson(
  BaseResponseOfMemberRemovedDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
